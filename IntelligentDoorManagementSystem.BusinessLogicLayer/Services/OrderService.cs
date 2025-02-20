using AutoMapper;
using BusinessLogicLayer.Helpers;
using BusinessLogicLayer.Models.Requests.OrderRequest;
using BusinessLogicLayer.Models.Responses.OrderResponse;
using BusinessLogicLayer.ServiceContracts;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.Subscription;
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

            if (!subscriptions.Any())
                return BaseResponse<OrderResponse>.ErrorResult("Không tìm thấy gói đăng ký hợp lệ.");

            var totalPrice = subscriptions.Sum(s => (s.DurationMonths ?? 1) == 12
                ? (s.BasePrice ?? 0) * 12
                : (s.BasePrice ?? 0));

            var orderCode = await GenerateOrderCodeAsync("ORD");

            var company = await _unitOfWork
                .GetRepositoryByEntity<Company>()
                .GetQueryable()
                .Include(c => c.Organization)
                .FirstOrDefaultAsync(c => c.Id == request.CompanyId);

            if (company == null)
                return BaseResponse<OrderResponse>.ErrorResult("Công ty không hợp lệ.");

            var startDate = DateTime.UtcNow;
            var endDate = startDate.AddMonths(subscriptions.Max(s => s.DurationMonths) ?? 1);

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
                StartDate = startDate,
                EndDate = endDate,
                OrderType = OrderType.NEW,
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
            return BaseResponse<OrderResponse>.SuccessResult(response, "Đơn hàng đã được tạo thành công.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi tạo đơn hàng.");
            return BaseResponse<OrderResponse>.ErrorResult("Lỗi trong quá trình tạo đơn hàng.");
        }
    }

    // public async Task<BaseResponse<OrderResponse>> GetOrderByIdAsync(Guid orderId)
    // {
    //     try
    //     {
    //         var order = await _repository
    //             .GetQueryable()
    //             .Include(o => o.Company)
    //             .ThenInclude(c => c.Organization)
    //             .Include(o => o.OrderSubscriptions) // ✅ Bao gồm danh sách OrderSubscriptions
    //             .ThenInclude(os => os.Subscription) // ✅ Bao gồm Subscription
    //             .FirstOrDefaultAsync(o => o.Id == orderId);
    //
    //         if (order == null) return BaseResponse<OrderResponse>.ErrorResult("Không tìm thấy đơn hàng.");
    //
    //         var response = _mapper.Map<OrderResponse>(order);
    //         return BaseResponse<OrderResponse>.SuccessResult(response);
    //     }
    //     catch (Exception ex)
    //     {
    //         _logger.LogError(ex, "Lỗi khi lấy đơn hàng theo ID.");
    //         return BaseResponse<OrderResponse>.ErrorResult("Lỗi trong quá trình truy xuất đơn hàng.");
    //     }
    // }
    public async Task<BaseResponse<OrderResponse>> GetOrderByIdAsync(Guid orderId)
    {
        try
        {
            var order = await _repository
                .GetQueryable()
                .Include(o => o.Company)
                .ThenInclude(c => c.Organization)
                .Include(o => o.OrderSubscriptions) // ✅ Bao gồm danh sách OrderSubscriptions
                .ThenInclude(os => os.Subscription) // ✅ Bao gồm Subscription
                .FirstOrDefaultAsync(o => o.Id == orderId);

            if (order == null) 
                return BaseResponse<OrderResponse>.ErrorResult("Không tìm thấy đơn hàng.");

            // ✅ Tạo response & ánh xạ SubscriptionIDs + danh sách Subscriptions
            var response = _mapper.Map<OrderResponse>(order);
            response.SubscriptionIDs = order.OrderSubscriptions.Select(os => os.Subscription.Id).ToList();
            response.Subscriptions = _mapper.Map<List<SubscriptionResponse>>(order.OrderSubscriptions.Select(os => os.Subscription).ToList());

            return BaseResponse<OrderResponse>.SuccessResult(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi lấy đơn hàng theo ID.");
            return BaseResponse<OrderResponse>.ErrorResult("Lỗi trong quá trình truy xuất đơn hàng.");
        }
    }



    public async Task<BaseResponse<List<OrderResponse>>> GetOrdersByUserIdAsync(Guid userId)
    {
        try
        {
            var orders = await _repository
                .GetQueryable()
                .Where(o => o.UserID == userId)
                .Include(o => o.Company)
                .ThenInclude(c => c.Organization)
                .Include(o => o.OrderSubscriptions) // ✅ Lấy danh sách Subscription
                .ThenInclude(os => os.Subscription)
                .ToListAsync();

            var response = orders.Select(order => new OrderResponse
            {
                Id = order.Id,
                UserID = order.UserID,
                SubscriptionIDs =
                    order.OrderSubscriptions.Select(os => os.Subscription.Id)
                        .ToList(), // ✅ Lấy danh sách Subscription ID
                TotalPrice = order.TotalPrice,
                OrderStatus = order.OrderStatus.ToString(), // ✅ Chuyển enum thành string
                Code = order.Code,
                CompanyId = order.CompanyId,
                CompanyName = order.Company?.CompanyName ?? "Unknown Company", // ✅ Tránh lỗi null
                OrganizationId = order.Company?.OrganizationID ?? Guid.Empty, // ✅ Tránh lỗi null
                OrganizationName =
                    order.Company?.Organization?.OrganizationName ?? "Unknown Organization" // ✅ Tránh lỗi null
            }).ToList();

            return BaseResponse<List<OrderResponse>>.SuccessResult(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi lấy danh sách đơn hàng của người dùng.");
            return BaseResponse<List<OrderResponse>>.ErrorResult(
                "Lỗi trong quá trình truy xuất đơn hàng của người dùng.");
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
            var query = _repository
                .GetQueryable()
                .Include(o => o.Company)
                .ThenInclude(c => c.Organization)
                .AsQueryable();

            if (!string.IsNullOrEmpty(searchTerm))
            {
                searchTerm = searchTerm.ToLower();
                query = query.Where(o =>
                    o.Code.ToLower().Contains(searchTerm) ||
                    (o.Company != null && o.Company.CompanyName.ToLower().Contains(searchTerm))
                );
            }

            query = orderBy?.ToLower() switch
            {
                "date" => query.OrderByDescending(o => o.CreatedDate),
                "status" => query.OrderBy(o => o.OrderStatus),
                "totalprice" => query.OrderByDescending(o => o.TotalPrice),
                _ => query.OrderByDescending(o => o.CreatedDate)
            };

            var totalCount = await query.CountAsync(cancellationToken);
            var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

            var orders = await query
                .Skip((pageIndex - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken);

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
            _logger.LogError(ex, "Lỗi khi lấy danh sách đơn hàng có phân trang.");
            return BaseListResponse<OrderResponse>.ErrorResult("Lỗi trong quá trình truy xuất danh sách đơn hàng.");
        }
    }

    private async Task<string> GetUserPersonName(string userId)
    {
        var user = await _unitOfWork
            .GetRepositoryByEntity<ApplicationUser>()
            .GetQueryable()
            .FirstOrDefaultAsync(u => u.Id.ToString() == userId);

        if (user == null) throw new UnauthorizedAccessException("Không tìm thấy người dùng.");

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