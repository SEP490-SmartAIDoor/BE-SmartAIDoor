using System.Linq.Dynamic.Core;
using AutoMapper;
using BusinessLogicLayer.Helpers;
using BusinessLogicLayer.Models.Requests.OrderRequest;
using BusinessLogicLayer.Models.Responses.OrderResponse;
using BusinessLogicLayer.ServiceContracts;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks.Interfaces;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services;

public class OrderService : BaseService<Order, OrderResponse, OrderRequest>, IOrderService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public OrderService(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ILogger<OrderService> logger,
        IHttpContextAccessor httpContextAccessor,
        IDistributedCache cache
    ) : base(unitOfWork, mapper, logger, cache)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public override async Task<BaseResponse<OrderResponse>> CreateAsync(OrderRequest request)
    {
        try
        {
            var currentUserId = UserHelper.GetCurrentUserId(_httpContextAccessor.HttpContext);
            var userPersonName = await GetUserPersonName(currentUserId);

            var subscriptions = await _unitOfWork
                .GetRepositoryByEntity<Subscription>()
                .GetQueryable()
                .Where(s => request.SubscriptionIDs.Contains(s.Id) && !s.IsDeleted)
                .ToListAsync();

            if (!subscriptions.Any()) return BaseResponse<OrderResponse>.ErrorResult("No valid subscriptions found.");

            var totalPrice = subscriptions.Sum(s => s.BasePrice);
            var orderCode = await GenerateOrderCodeAsync("ORD");
            var company = await _unitOfWork
                .GetRepositoryByEntity<Company>()
                .GetQueryable()
                .Include(c => c.Organization)
                .FirstOrDefaultAsync(c => c.Id == request.CompanyId);

            if (company == null) return BaseResponse<OrderResponse>.ErrorResult("Invalid company.");

            var order = new Order
            {
                Id = Guid.NewGuid(),
                UserID = Guid.Parse(currentUserId),
                CompanyId = request.CompanyId,
                Code = orderCode,
                TotalPrice = totalPrice,
                OrderStatus = OrderStatus.PENDING,
                CreatedBy = userPersonName,
                LastUpdatedBy = userPersonName,
                CreatedDate = DateTime.UtcNow,
                LastUpdatedDate = DateTime.UtcNow,

                Company = company
            };

            order.OrderSubscriptions = subscriptions.Select(s => new OrderSubscription
            {
                OrderId = order.Id,
                SubscriptionId = s.Id
            }).ToList();

            await _unitOfWork.GetRepositoryByEntity<Order>().AddAsync(order);
            await _unitOfWork.SaveChangesAsync();

            var response = _mapper.Map<OrderResponse>(order);
            return BaseResponse<OrderResponse>.SuccessResult(response, "Order created successfully.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in CreateOrderAsync");
            return BaseResponse<OrderResponse>.ErrorResult("Error creating order.");
        }
    }


    public async Task<BaseResponse<List<OrderResponse>>> GetOrdersByUserIdAsync(Guid userId)
    {
        try
        {
            var orders = await _repository
                .GetQueryable()
                .Where(o => o.UserID == userId)
                .ToListAsync();

            var response = _mapper.Map<List<OrderResponse>>(orders);

            return BaseResponse<List<OrderResponse>>.SuccessResult(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in GetOrdersByUserIdAsync");
            return BaseResponse<List<OrderResponse>>.ErrorResult("Error retrieving user orders");
        }
    }

    public async Task<BaseResponse<OrderResponse>> GetOrderByIdAsync(Guid orderId)
    {
        try
        {
            var order = await _repository
                .GetQueryable()
                .Include(o => o.OrderSubscriptions)
                .FirstOrDefaultAsync(o => o.Id == orderId);

            if (order == null) return BaseResponse<OrderResponse>.ErrorResult("Order not found.");

            var response = _mapper.Map<OrderResponse>(order);
            return BaseResponse<OrderResponse>.SuccessResult(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in GetOrderByIdAsync");
            return BaseResponse<OrderResponse>.ErrorResult("Error retrieving order.");
        }
    }

    public async Task<BaseListResponse<OrderResponse>> GetPagedOrdersAsync(
        int pageIndex,
        int pageSize,
        string searchTerm,
        string orderBy,
        CancellationToken cancellationToken)
    {
        try
        {
            var query = _repository.GetQueryable();

            if (!string.IsNullOrEmpty(searchTerm))
                query = query.Where(o =>
                    o.Code.Contains(searchTerm) || o.ApplicationUser.PersonName.Contains(searchTerm));

            if (!string.IsNullOrEmpty(orderBy))
                switch (orderBy.ToLower())
                {
                    case "date":
                        query = query.OrderBy(o => o.CreatedDate);
                        break;
                    case "status":
                        query = query.OrderBy(o => o.OrderStatus);
                        break;
                    default:
                        query = query.OrderBy(o => o.CreatedDate);
                        break;
                }

            var totalCount = await query.CountAsync();
            var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

            var orders = await query
                .Skip((pageIndex - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var responses = _mapper.Map<List<OrderResponse>>(orders);

            return BaseListResponse<OrderResponse>.SuccessResult(
                responses,
                totalCount,
                pageSize,
                pageIndex
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in GetPagedOrdersAsync");
            return BaseListResponse<OrderResponse>.ErrorResult("Error retrieving orders.");
        }
    }

    public async Task<BaseListResponse<Models.Responses.UserResponse.OrderResponse>> GetOrders(int pageNumber,
        int pageSize, string sortBy, string sortDirection, string searchTerm)
    {
        var orderRepository = _unitOfWork.GetRepositoryByEntity<Order>();
        var query = orderRepository.GetQueryable();
        if (!string.IsNullOrWhiteSpace(searchTerm))
            query = query.Where(o =>
                o.Code.Contains(searchTerm) || o.ApplicationUser.PersonName.Contains(searchTerm) ||
                o.OrderSubscriptions.Any(os => os.Subscription.SubscriptionName.Contains(searchTerm)));
        query = query.Where(o => o.IsDeleted == false);
        query = query.OrderByDescending(o => o.CreatedDate);
        query = query.Include(o => o.OrderSubscriptions)
            .ThenInclude(os => os.Subscription)
            .Include(o => o.Payment)
            .Include(o => o.Company);
        var totalCount = await query.CountAsync();
        if (!string.IsNullOrWhiteSpace(sortBy))
        {
            sortDirection = sortDirection?.ToLower() == "desc" ? "desc" : "asc";
            query = query.OrderBy($"{sortBy} {sortDirection}");
        }

        query = query.Skip((pageNumber - 1) * pageSize)
            .Take(pageSize);
        var orders = await query.ToListAsync();
        var mapOrders = _mapper.Map<IEnumerable<Models.Responses.UserResponse.OrderResponse>>(orders);
        return BaseListResponse<Models.Responses.UserResponse.OrderResponse>.SuccessResult(
            mapOrders.ToList(),
            totalCount,
            pageSize,
            pageNumber,
            "Lấy đơn hàng thành công!"
        );
    }

    public async Task<BaseResponse<Models.Responses.UserResponse.OrderResponse>> GetOrderDetails(Guid id)
    {
        var repository = _unitOfWork.GetRepositoryByEntity<Order>();
        var order = await repository.GetQueryable()
            .Include(o => o.OrderSubscriptions)
            .ThenInclude(os => os.Subscription)
            .Include(o => o.Payment)
            .Include(o => o.Company)
            .FirstOrDefaultAsync(o => o.Id == id);
        if (order == null)
            return BaseResponse<Models.Responses.UserResponse.OrderResponse>.ErrorResult("Không tìm  thấy đơn hàng!");
        if (order.IsDeleted)
            return BaseResponse<Models.Responses.UserResponse.OrderResponse>.ErrorResult("Đơn hàng đã bị xóa!");
        var response = _mapper.Map<Models.Responses.UserResponse.OrderResponse>(order);
        return BaseResponse<Models.Responses.UserResponse.OrderResponse>.SuccessResult(response,
            "Đơn hàng được lấy thành công!");
    }

    private async Task<string> GetUserPersonName(string userId)
    {
        var user = await _unitOfWork
            .GetRepositoryByEntity<ApplicationUser>()
            .GetQueryable()
            .FirstOrDefaultAsync(u => u.Id.ToString() == userId);

        if (user == null) throw new UnauthorizedAccessException("User not found.");

        return user.PersonName;
    }

    protected virtual async Task<string> GenerateOrderCodeAsync(string entityPrefix)
    {
        var now = DateTime.UtcNow;
        var today = now.Date;
        var tomorrow = today.AddDays(1);

        var orderCount = await _unitOfWork.GetRepositoryByEntity<Order>()
            .GetQueryable()
            .CountAsync(o => o.CreatedDate >= today && o.CreatedDate < tomorrow);

        var sequence = (orderCount + 1).ToString("D6");

        return $"{entityPrefix}-{now:ddMMyyyy}-{sequence}";
    }
}