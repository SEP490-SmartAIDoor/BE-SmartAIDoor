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

            var company = await _unitOfWork
                .GetRepositoryByEntity<Company>()
                .GetQueryable()
                .Include(c => c.Organization)
                .Include(c => c.Orders)
                .ThenInclude(o => o.OrderSubscriptions)
                .ThenInclude(os => os.Subscription)
                .FirstOrDefaultAsync(c => c.Id == request.CompanyId);

            if (company == null)
                return BaseResponse<OrderResponse>.ErrorResult("Công ty không hợp lệ.");

            var activeOrders = company.Orders
                .Where(o => o.OrderStatus == OrderStatus.COMPLETED && o.EndDate > DateTime.UtcNow)
                .ToList();

            if (activeOrders.Any())
            {
                var latestOrder = activeOrders.OrderByDescending(o => o.EndDate).FirstOrDefault();
                if (latestOrder != null && latestOrder.EndDate.HasValue)
                {
                    var remainingDays = (latestOrder.EndDate.Value - DateTime.UtcNow).TotalDays;
                    if (remainingDays > 3)
                        return BaseResponse<OrderResponse>.ErrorResult(
                            "Công ty đã có gói đăng ký hoạt động và chỉ có thể đăng ký thêm khi còn 3 ngày hoặc ít hơn trước khi hết hạn.");
                }
            }

            var subscriptions = await _unitOfWork
                .GetRepositoryByEntity<Subscription>()
                .GetQueryable()
                .Where(s => request.SubscriptionIDs.Contains(s.Id) && !s.IsDeleted)
                .ToListAsync();

            if (!subscriptions.Any())
                return BaseResponse<OrderResponse>.ErrorResult("Không tìm thấy gói đăng ký hợp lệ.");

            var totalPrice = subscriptions.Sum(s => s.DurationMonths == 12
                ? s.BasePrice * 12
                : s.BasePrice);

            var totalMinEmployees = subscriptions.Sum(s => s.MinEmployees);
            var totalMaxEmployees = subscriptions.Sum(s => s.MaxEmployees);
            var totalDevices = subscriptions.Sum(s => s.DeviceCount);

            var orderCode = await GenerateOrderCodeAsync("ORD");

            var startDate = DateTime.UtcNow;
            var endDate = startDate.AddMonths(subscriptions.Max(s => s.DurationMonths));

            var order = new Order
            {
                Id = Guid.NewGuid(),
                UserID = Guid.Parse(currentUserId),
                CompanyId = request.CompanyId,
                Code = orderCode,
                TotalPrice = totalPrice,
                TotalMinEmployees = totalMinEmployees,
                TotalMaxEmployees = totalMaxEmployees,
                TotalDevices = totalDevices,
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

            var deviceRepo = _unitOfWork.GetRepositoryByEntity<Device>();
            var devices = await deviceRepo.GetQueryable()
                .Where(d => d.DeviceAssignments.Any(da =>
                    da.Gate.GateAssignments.Any(ga => ga.Room.Location.Company.Id == company.Id)))
                .ToListAsync();

            foreach (var device in devices)
            {
                if (device.Status != DeviceStatus.AVAILABLE)
                {
                    device.Status = DeviceStatus.AVAILABLE;
                    deviceRepo.Update(device);
                }
            }

            var gateAssignmentRepo = _unitOfWork.GetRepositoryByEntity<GateAssignment>();
            var roomRepo = _unitOfWork.GetRepositoryByEntity<Room>();
            var rooms = await roomRepo.GetQueryable()
                .Include(r => r.GateAssignments)
                .Where(r => r.Location.Company.Id == company.Id)
                .ToListAsync();

            foreach (var room in rooms)
            {
                foreach (var gateAssignment in room.GateAssignments)
                {
                    if (gateAssignment.IsDeleted)
                    {
                        gateAssignment.IsDeleted = false;
                        gateAssignmentRepo.Update(gateAssignment);
                    }
                }
            }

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

    public async Task<BaseResponse<OrderResponse>> GetOrderByIdAsync(Guid orderId)
    {
        try
        {
            var order = await _repository
                .GetQueryable()
                .Include(o => o.Company)
                .ThenInclude(c => c.Organization)
                .Include(o => o.OrderSubscriptions)
                .ThenInclude(os => os.Subscription)
                .FirstOrDefaultAsync(o => o.Id == orderId);

            if (order == null)
                return BaseResponse<OrderResponse>.ErrorResult("Không tìm thấy đơn hàng.");

            var response = _mapper.Map<OrderResponse>(order);
            response.SubscriptionIDs = order.OrderSubscriptions.Select(os => os.Subscription.Id).ToList();
            response.Subscriptions =
                _mapper.Map<List<SubscriptionResponse>>(order.OrderSubscriptions.Select(os => os.Subscription)
                    .ToList());

            return BaseResponse<OrderResponse>.SuccessResult(response);
        }
        catch (Exception ex)
        {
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
                .Include(o => o.OrderSubscriptions)
                .ThenInclude(os => os.Subscription)
                .ToListAsync();

            var response = orders.Select(order => new OrderResponse
            {
                Id = order.Id,
                UserID = order.UserID,
                SubscriptionIDs =
                    order.OrderSubscriptions.Select(os => os.Subscription.Id)
                        .ToList(),
                TotalPrice = order.TotalPrice,
                OrderStatus = order.OrderStatus,
                Code = order.Code,
                CompanyId = order.CompanyId,
                CompanyName = order.Company?.CompanyName ?? "Unknown Company",
                OrganizationId = order.Company?.OrganizationID ?? Guid.Empty,
                OrganizationName =
                    order.Company?.Organization?.OrganizationName ?? "Unknown Organization"
            }).ToList();

            return BaseResponse<List<OrderResponse>>.SuccessResult(response);
        }
        catch (Exception ex)
        {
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
            return BaseListResponse<OrderResponse>.ErrorResult("Lỗi trong quá trình truy xuất danh sách đơn hàng.");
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