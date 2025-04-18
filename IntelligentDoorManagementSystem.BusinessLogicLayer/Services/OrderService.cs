using System;
using System.Linq;
using System.Linq.Dynamic.Core;
using System.Threading;
using System.Threading.Tasks;
using AutoMapper;
using BusinessLogicLayer.Helpers;
using BusinessLogicLayer.Models.Requests.OrderRequest;
using BusinessLogicLayer.Models.Responses.OrderResponse;
using BusinessLogicLayer.ServiceContracts;
using DataAccessLayer.Enums;
using DataAccessLayer.Repositories;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.Subscription;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks.Interfaces;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services
{
    public class OrderService : BaseService<Order, OrderResponse, OrderRequest>, IOrderService
    {
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IDeviceService _deviceService;

        public OrderService(
            IUnitOfWork unitOfWork,
            IDeviceService deviceService,
            IMapper mapper,
            ILogger<OrderService> logger,
            IHttpContextAccessor httpContextAccessor,
            IDistributedCache cache
        ) : base(unitOfWork, mapper, logger, cache)
        {
            _httpContextAccessor = httpContextAccessor;
            _deviceService = deviceService;
        }

        private async Task<(double mobileMaintenancePrice, double employeePrice, double cloudPrice)>
            GetFeaturePricesAsync(CancellationToken cancellationToken = default)
        {
            var cacheKeyPrefix = "FeaturePrice_";
            var cacheKeys = new[]
            {
                $"{cacheKeyPrefix}{FeatureType.MobileMaintenance}",
                $"{cacheKeyPrefix}{FeatureType.Employee}",
                $"{cacheKeyPrefix}{FeatureType.Cloud}"
            };

            double mobileMaintenancePrice = 0.0;
            double employeePrice = 0.0;
            double cloudPrice = 0.0;

            // Kiểm tra cache
            var cachedPrices = new Dictionary<string, double>();
            foreach (var cacheKey in cacheKeys)
            {
                var cachedPrice = await _cache.GetStringAsync(cacheKey, cancellationToken);
                if (!string.IsNullOrEmpty(cachedPrice) && double.TryParse(cachedPrice, out var price))
                {
                    cachedPrices[cacheKey] = price;
                }
            }

            mobileMaintenancePrice =
                cachedPrices.GetValueOrDefault($"{cacheKeyPrefix}{FeatureType.MobileMaintenance}", 0.0);
            employeePrice = cachedPrices.GetValueOrDefault($"{cacheKeyPrefix}{FeatureType.Employee}", 0.0);
            cloudPrice = cachedPrices.GetValueOrDefault($"{cacheKeyPrefix}{FeatureType.Cloud}", 0.0);

            // Nếu thiếu bất kỳ giá nào, truy vấn cơ sở dữ liệu
            if (mobileMaintenancePrice == 0.0 || employeePrice == 0.0 || cloudPrice == 0.0)
            {
                var featurePricings = await _unitOfWork
                    .GetRepository<IFeaturePricingRepository>()
                    .GetQueryable()
                    .AsNoTracking()
                    .Where(fp => !fp.IsDeleted &&
                                 (fp.FeatureType == FeatureType.MobileMaintenance ||
                                  fp.FeatureType == FeatureType.Employee ||
                                  fp.FeatureType == FeatureType.Cloud))
                    .ToDictionaryAsync(fp => fp.FeatureType.ToString(), fp => fp.Price, cancellationToken);

                mobileMaintenancePrice =
                    featurePricings.GetValueOrDefault(FeatureType.MobileMaintenance.ToString(), 0.0);
                employeePrice = featurePricings.GetValueOrDefault(FeatureType.Employee.ToString(), 0.0);
                cloudPrice = featurePricings.GetValueOrDefault(FeatureType.Cloud.ToString(), 0.0);

                // Ghi log nếu thiếu bản ghi, nhưng không ghi log cho MobileMaintenance nếu giá là 0
                if (employeePrice == 0.0)
                    _logger.LogWarning("Không tìm thấy FeaturePricing cho FeatureType.Employee.");
                if (cloudPrice == 0.0)
                    _logger.LogWarning("Không tìm thấy FeaturePricing cho FeatureType.Cloud.");

                // Lưu vào cache
                var cacheOptions = new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(1)
                };
                // Luôn lưu cache cho MobileMaintenance, kể cả khi giá là 0
                await _cache.SetStringAsync($"{cacheKeyPrefix}{FeatureType.MobileMaintenance}",
                    mobileMaintenancePrice.ToString(), cacheOptions, cancellationToken);
                if (employeePrice > 0)
                    await _cache.SetStringAsync($"{cacheKeyPrefix}{FeatureType.Employee}", employeePrice.ToString(),
                        cacheOptions, cancellationToken);
                if (cloudPrice > 0)
                    await _cache.SetStringAsync($"{cacheKeyPrefix}{FeatureType.Cloud}", cloudPrice.ToString(),
                        cacheOptions, cancellationToken);
            }

            return (mobileMaintenancePrice, employeePrice, cloudPrice);
        }

        private async Task<double> GetDevicePriceAsync(CancellationToken cancellationToken = default)
        {
            var cacheKey = "DeviceFeaturePrice";
            var cachedPrice = await _cache.GetStringAsync(cacheKey, cancellationToken);
            if (!string.IsNullOrEmpty(cachedPrice) && double.TryParse(cachedPrice, out var price))
            {
                return price;
            }

            var deviceFeature = await _unitOfWork
                .GetRepository<IFeaturePricingRepository>()
                .GetQueryable()
                .FirstOrDefaultAsync(fp => fp.FeatureType == FeatureType.Device && !fp.IsDeleted, cancellationToken);

            if (deviceFeature == null)
            {
                _logger.LogError("Không tìm thấy FeaturePricing cho FeatureType.Device");
                return 0;
            }

            await _cache.SetStringAsync(cacheKey, deviceFeature.Price.ToString(), new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(1)
            }, cancellationToken);

            return deviceFeature.Price;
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
                    .OrderByDescending(o => o.EndDate)
                    .ToList();

                var subscriptions = await _unitOfWork
                    .GetRepositoryByEntity<Subscription>()
                    .GetQueryable()
                    .Where(s => request.SubscriptionIDs.Contains(s.Id) && !s.IsDeleted)
                    .ToListAsync();

                if (!subscriptions.Any())
                    return BaseResponse<OrderResponse>.ErrorResult("Không tìm thấy gói đăng ký hợp lệ.");

                var totalPrice = subscriptions.Sum(s => s.BasePrice);
                var totalMaxEmployees = subscriptions.Sum(s => s.MaxEmployees);
                var totalDevices = subscriptions.Sum(s => s.DeviceCount);
                var orderCode = await GenerateOrderCodeAsync("ORD");

                var devicePrice = await GetDevicePriceAsync();
                if (devicePrice == 0)
                {
                    return BaseResponse<OrderResponse>.ErrorResult(
                        "Không thể tính giá hàng tháng vì thiếu thông tin FeaturePricing cho thiết bị.");
                }

                if (!activeOrders.Any())
                {
                    var startDate = DateTime.UtcNow;
                    var endDate = startDate.AddMonths(subscriptions.Max(s => s.DurationMonths));

                    var newOrder = new Order
                    {
                        Id = Guid.NewGuid(),
                        UserID = Guid.Parse(currentUserId),
                        CompanyId = request.CompanyId,
                        Code = orderCode,
                        TotalPrice = totalPrice,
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

                    newOrder.OrderSubscriptions = subscriptions.Select(s => new OrderSubscription
                    {
                        OrderId = newOrder.Id,
                        SubscriptionId = s.Id
                    }).ToList();

                    await _unitOfWork.GetRepositoryByEntity<Order>().AddAsync(newOrder);
                    await _unitOfWork.SaveChangesAsync();
                    await _deviceService.EnableDevicesAndGatesAsync(company);

                    var responseNew =
                        _mapper.Map<OrderResponse>(newOrder, opts => { opts.Items["DevicePrice"] = devicePrice; });
                    return BaseResponse<OrderResponse>.SuccessResult(responseNew,
                        "Đơn hàng (NEW) đã được tạo thành công.");
                }
                else
                {
                    var latestOrder = activeOrders.FirstOrDefault();
                    if (latestOrder?.EndDate == null)
                    {
                        return BaseResponse<OrderResponse>.ErrorResult("Không xác định được hạn cũ để gia hạn.");
                    }

                    var remainingDays = (latestOrder.EndDate.Value - DateTime.UtcNow).TotalDays;

                    if (remainingDays > 7)
                    {
                        return BaseResponse<OrderResponse>.ErrorResult(
                            "Công ty đã có gói đăng ký hoạt động (còn hơn 7 ngày). " +
                            "Chỉ có thể đăng ký/gia hạn thêm khi còn 7 ngày hoặc ít hơn trước khi hết hạn."
                        );
                    }

                    latestOrder.OrderStatus = OrderStatus.CANCELLED;
                    _unitOfWork.GetRepositoryByEntity<Order>().Update(latestOrder);

                    var startDateRenew = DateTime.UtcNow;
                    var endDateRenew = startDateRenew.AddMonths(subscriptions.Max(s => s.DurationMonths));

                    var totalSubscriptionPrice = totalPrice - (totalDevices * devicePrice);

                    var renewOrder = new Order
                    {
                        Id = Guid.NewGuid(),
                        UserID = Guid.Parse(currentUserId),
                        CompanyId = request.CompanyId,
                        Code = orderCode,
                        TotalPrice = totalSubscriptionPrice,
                        TotalMaxEmployees = totalMaxEmployees,
                        TotalDevices = totalDevices,
                        OrderStatus = OrderStatus.PENDING,
                        CreatedBy = userPersonName,
                        LastUpdatedBy = userPersonName,
                        CreatedDate = DateTime.UtcNow,
                        LastUpdatedDate = DateTime.UtcNow,
                        StartDate = startDateRenew,
                        EndDate = endDateRenew,
                        OrderType = OrderType.RENEW,
                        Company = company
                    };

                    renewOrder.OrderSubscriptions = subscriptions.Select(s => new OrderSubscription
                    {
                        OrderId = renewOrder.Id,
                        SubscriptionId = s.Id
                    }).ToList();

                    await _unitOfWork.GetRepositoryByEntity<Order>().AddAsync(renewOrder);
                    await _unitOfWork.SaveChangesAsync();
                    await _deviceService.EnableDevicesAndGatesAsync(company);

                    var responseRenew = _mapper.Map<OrderResponse>(renewOrder,
                        opts => { opts.Items["DevicePrice"] = devicePrice; });
                    return BaseResponse<OrderResponse>.SuccessResult(
                        responseRenew,
                        $"Đã gia hạn (RENEW) thành công, tạo đơn hàng: {renewOrder.Code}.");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tạo/renew đơn hàng.");
                return BaseResponse<OrderResponse>.ErrorResult("Lỗi trong quá trình tạo/renew đơn hàng.");
            }
        }

        public async
            Task<BaseListResponse<SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.UserResponse.
                OrderResponse>> GetOrdersbyUser(
                int pageNumber,
                int pageSize,
                string sortBy,
                string sortDirection,
                string searchTerm,
                CancellationToken cancellationToken = default)
        {
            try
            {
                // Validate pagination parameters
                if (pageNumber < 1 || pageSize < 1)
                {
                    _logger.LogWarning("Invalid pagination parameters: pageNumber={PageNumber}, pageSize={PageSize}",
                        pageNumber, pageSize);
                    return BaseListResponse<SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.
                            UserResponse.OrderResponse>
                        .ErrorResult("Invalid pagination parameters: pageNumber and pageSize must be greater than 0.");
                }

                // Get current user ID
                var userId = GetCurrentUserId();
                if (userId == Guid.Empty)
                {
                    _logger.LogWarning("No valid user ID found in HTTP context.");
                    return BaseListResponse<SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.
                            UserResponse.OrderResponse>
                        .ErrorResult("User information not found or invalid.");
                }

                // Build query
                var orderRepository = _unitOfWork.GetRepositoryByEntity<Order>();
                var query = orderRepository.GetQueryable()
                    .Where(o => !o.IsDeleted && o.UserID == userId);

                // Apply search filter
                if (!string.IsNullOrWhiteSpace(searchTerm))
                {
                    searchTerm = searchTerm.Trim().ToLower();
                    query = query.Where(o =>
                        o.Code.ToLower().Contains(searchTerm) ||
                        (o.ApplicationUser != null && o.ApplicationUser.PersonName.ToLower().Contains(searchTerm)) ||
                        o.OrderSubscriptions.Any(os =>
                            os.Subscription != null &&
                            os.Subscription.SubscriptionName.ToLower().Contains(searchTerm)));
                }

                // Apply sorting
                if (!string.IsNullOrWhiteSpace(sortBy))
                {
                    bool isDescending = sortDirection?.ToLower() == "desc";
                    switch (sortBy.ToLower())
                    {
                        case "code":
                            query = isDescending ? query.OrderByDescending(o => o.Code) : query.OrderBy(o => o.Code);
                            break;
                        case "createddate":
                            query = isDescending
                                ? query.OrderByDescending(o => o.CreatedDate)
                                : query.OrderBy(o => o.CreatedDate);
                            break;
                        default:
                            _logger.LogInformation(
                                "Invalid sortBy parameter '{SortBy}', defaulting to CreatedDate descending.", sortBy);
                            query = query.OrderByDescending(o => o.CreatedDate);
                            break;
                    }
                }
                else
                {
                    query = query.OrderByDescending(o => o.CreatedDate);
                }

                // Include related data
                query = query
                    .AsSplitQuery()
                    .Include(o => o.OrderSubscriptions)
                    .ThenInclude(os => os.Subscription)
                    .Include(o => o.Payment)
                    .Include(o => o.Company)
                    .ThenInclude(c => c.Organization);

                // Get total count
                var totalCount = await query.CountAsync(cancellationToken);
                if (totalCount == 0)
                {
                    _logger.LogInformation("No orders found for user ID {UserId}.", userId);
                    return BaseListResponse<SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.
                            UserResponse.OrderResponse>
                        .SuccessResult(
                            data: new List<SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.
                                UserResponse.OrderResponse>(),
                            totalCount: 0,
                            pageSize: pageSize,
                            currentPage: pageNumber,
                            message: "No orders found for the user.");
                }

                // Apply pagination
                query = query.Skip((pageNumber - 1) * pageSize).Take(pageSize);
                var orders = await query.ToListAsync(cancellationToken);

                // Get feature pricing
                var (mobileMaintenancePrice, employeePrice, cloudPrice) =
                    await GetFeaturePricesAsync(cancellationToken);
                if (mobileMaintenancePrice == 0.0 || employeePrice == 0.0 || cloudPrice == 0.0)
                {
                    _logger.LogWarning(
                        "Missing or zero pricing for one or more FeatureTypes: MobileMaintenance={MobileMaintenancePrice}, Employee={EmployeePrice}, Cloud={CloudPrice}",
                        mobileMaintenancePrice, employeePrice, cloudPrice);
                    // Continue with mapping, but log the issue
                }

                // Map orders to response
                var mappedOrders = orders.Select(order =>
                    _mapper
                        .Map<SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.UserResponse.
                            OrderResponse>(order, opts =>
                        {
                            opts.Items["MobileMaintenancePrice"] = mobileMaintenancePrice;
                            opts.Items["EmployeePrice"] = employeePrice;
                            opts.Items["CloudPrice"] = cloudPrice;
                        })).ToList();

                // Calculate total pages
                var totalPages = (int)Math.Ceiling((double)totalCount / pageSize);

                return BaseListResponse<SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.UserResponse
                        .OrderResponse>
                    .SuccessResult(
                        data: mappedOrders,
                        totalCount: totalCount,
                        pageSize: pageSize,
                        currentPage: pageNumber,
                        message: "Orders retrieved successfully.");
            }
            catch (DbUpdateException dbEx)
            {
                _logger.LogError(dbEx, "Database error while retrieving orders for user ID {UserId}.",
                    GetCurrentUserId());
                return BaseListResponse<SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.UserResponse
                        .OrderResponse>
                    .ErrorResult("A database error occurred while retrieving orders.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error while retrieving orders for user ID {UserId}.",
                    GetCurrentUserId());
                return BaseListResponse<SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.UserResponse
                        .OrderResponse>
                    .ErrorResult("An unexpected error occurred while retrieving orders.");
            }
        }

        public async Task<BaseResponse<OrderResponse>> CreateOrderAsync(OrderRequest request)
        {
            try
            {
                var userPersonName = await GetUserPersonName(request.UserID.ToString());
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
                    .OrderByDescending(o => o.EndDate)
                    .ToList();

                var subscriptions = await _unitOfWork
                    .GetRepositoryByEntity<Subscription>()
                    .GetQueryable()
                    .Where(s => request.SubscriptionIDs.Contains(s.Id) && !s.IsDeleted)
                    .ToListAsync();

                if (!subscriptions.Any())
                    return BaseResponse<OrderResponse>.ErrorResult("Không tìm thấy gói đăng ký hợp lệ.");

                var totalPrice = subscriptions.Sum(s => s.BasePrice);
                var totalMaxEmployees = subscriptions.Sum(s => s.MaxEmployees);
                var totalDevices = subscriptions.Sum(s => s.DeviceCount);
                var orderCode = await GenerateOrderCodeAsync("ORD");

                var devicePrice = await GetDevicePriceAsync();
                if (devicePrice == 0)
                {
                    return BaseResponse<OrderResponse>.ErrorResult(
                        "Không thể tính giá hàng tháng vì thiếu thông tin FeaturePricing cho thiết bị.");
                }

                if (!activeOrders.Any())
                {
                    var startDate = DateTime.UtcNow;
                    var endDate = startDate.AddMonths(subscriptions.Max(s => s.DurationMonths));

                    var newOrder = new Order
                    {
                        Id = Guid.NewGuid(),
                        UserID = (Guid)request.UserID,
                        CompanyId = request.CompanyId,
                        Code = orderCode,
                        TotalPrice = totalPrice,
                        TotalMaxEmployees = totalMaxEmployees,
                        TotalDevices = totalDevices,
                        OrderStatus = OrderStatus.PENDING,
                        CreatedBy = userPersonName,
                        LastUpdatedBy = userPersonName,
                        CreatedDate = DateTime.UtcNow,
                        LastUpdatedDate = DateTime.UtcNow,
                        StartDate = DateTime.UtcNow,
                        EndDate = endDate,
                        OrderType = OrderType.NEW,
                        Company = company
                    };

                    newOrder.OrderSubscriptions = subscriptions.Select(s => new OrderSubscription
                    {
                        OrderId = newOrder.Id,
                        SubscriptionId = s.Id
                    }).ToList();

                    await _unitOfWork.GetRepositoryByEntity<Order>().AddAsync(newOrder);
                    await _unitOfWork.SaveChangesAsync();
                    await _deviceService.EnableDevicesAndGatesAsync(company);

                    var responseNew =
                        _mapper.Map<OrderResponse>(newOrder, opts => { opts.Items["DevicePrice"] = devicePrice; });
                    return BaseResponse<OrderResponse>.SuccessResult(responseNew,
                        "Đơn hàng (NEW) đã được tạo thành công.");
                }
                else
                {
                    var latestOrder = activeOrders.FirstOrDefault();
                    if (latestOrder?.EndDate == null)
                    {
                        return BaseResponse<OrderResponse>.ErrorResult("Không xác định được hạn cũ để gia hạn.");
                    }

                    var remainingDays = (latestOrder.EndDate.Value - DateTime.UtcNow).TotalDays;
                    if (remainingDays > 7)
                    {
                        return BaseResponse<OrderResponse>.ErrorResult(
                            "Công ty đã có gói đăng ký hoạt động (còn hơn 7 ngày). " +
                            "Chỉ có thể đăng ký/gia hạn thêm khi còn 7 ngày hoặc ít hơn trước khi hết hạn."
                        );
                    }

                    latestOrder.OrderStatus = OrderStatus.CANCELLED;
                    _unitOfWork.GetRepositoryByEntity<Order>().Update(latestOrder);

                    var startDateRenew = DateTime.UtcNow;
                    var endDateRenew = startDateRenew.AddMonths(subscriptions.Max(s => s.DurationMonths));

                    var totalSubscriptionPrice = totalPrice - (totalDevices * devicePrice);

                    var renewOrder = new Order
                    {
                        Id = Guid.NewGuid(),
                        UserID = (Guid)request.UserID,
                        CompanyId = request.CompanyId,
                        Code = orderCode,
                        TotalPrice = totalSubscriptionPrice,
                        TotalMaxEmployees = totalMaxEmployees,
                        TotalDevices = totalDevices,
                        OrderStatus = OrderStatus.PENDING,
                        CreatedBy = userPersonName,
                        LastUpdatedBy = userPersonName,
                        CreatedDate = DateTime.UtcNow,
                        LastUpdatedDate = DateTime.UtcNow,
                        StartDate = startDateRenew,
                        EndDate = endDateRenew,
                        OrderType = OrderType.RENEW,
                        Company = company
                    };

                    renewOrder.OrderSubscriptions = subscriptions.Select(s => new OrderSubscription
                    {
                        OrderId = renewOrder.Id,
                        SubscriptionId = s.Id
                    }).ToList();

                    await _unitOfWork.GetRepositoryByEntity<Order>().AddAsync(renewOrder);
                    await _unitOfWork.SaveChangesAsync();
                    await _deviceService.EnableDevicesAndGatesAsync(company);

                    var responseRenew = _mapper.Map<OrderResponse>(renewOrder,
                        opts => { opts.Items["DevicePrice"] = devicePrice; });
                    return BaseResponse<OrderResponse>.SuccessResult(
                        responseRenew,
                        $"Đã gia hạn (RENEW) thành công, tạo đơn hàng: {renewOrder.Code}.");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tạo/renew đơn hàng.");
                return BaseResponse<OrderResponse>.ErrorResult("Lỗi trong quá trình tạo/renew đơn hàng.");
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

                // Lấy giá FeaturePricing
                var (mobileMaintenancePrice, employeePrice, cloudPrice) = await GetFeaturePricesAsync();
                // Ghi log cảnh báo nếu thiếu giá, nhưng không trả về lỗi
                if (mobileMaintenancePrice == 0.0 || employeePrice == 0.0 || cloudPrice == 0.0)
                {
                    _logger.LogWarning(
                        "Thiếu hoặc giá bằng 0 cho một hoặc nhiều FeatureType: MobileMaintenance={MobileMaintenancePrice}, Employee={EmployeePrice}, Cloud={CloudPrice}",
                        mobileMaintenancePrice, employeePrice, cloudPrice);
                }

                // Ánh xạ với giá FeaturePricing
                var response = _mapper.Map<OrderResponse>(order, opts =>
                {
                    opts.Items["MobileMaintenancePrice"] = mobileMaintenancePrice;
                    opts.Items["EmployeePrice"] = employeePrice;
                    opts.Items["CloudPrice"] = cloudPrice;
                });

                return BaseResponse<OrderResponse>.SuccessResult(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi trong quá trình truy xuất đơn hàng.");
                return BaseResponse<OrderResponse>.ErrorResult("Lỗi trong quá trình truy xuất đơn hàng.");
            }
        }

        public async Task<BaseResponse<List<OrderResponse>>> GetOrdersByUserIdAsync(Guid userId)
        {
            try
            {
                var orders = await _unitOfWork.GetRepositoryByEntity<Order>()
                    .GetQueryable()
                    .Where(o => !o.IsDeleted && o.UserID == userId)
                    .Include(o => o.OrderSubscriptions)
                    .ThenInclude(os => os.Subscription)
                    .ToListAsync();

                if (!orders.Any())
                    return BaseResponse<List<OrderResponse>>.SuccessResult(new List<OrderResponse>(),
                        "No orders found.");

                var (mobileMaintenancePrice, employeePrice, cloudPrice) = await GetFeaturePricesAsync();
                var mappedOrders = orders.Select(order =>
                    _mapper.Map<OrderResponse>(order, opts =>
                    {
                        opts.Items["MobileMaintenancePrice"] = mobileMaintenancePrice;
                        opts.Items["EmployeePrice"] = employeePrice;
                        opts.Items["CloudPrice"] = cloudPrice;
                    })).ToList();

                return BaseResponse<List<OrderResponse>>.SuccessResult(mappedOrders, "Orders retrieved successfully.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving orders for user ID {UserId}.", userId);
                return BaseResponse<List<OrderResponse>>.ErrorResult("An error occurred while retrieving orders.");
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
                    .Include(o => o.OrderSubscriptions)
                    .ThenInclude(os => os.Subscription)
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
                var orders = await query
                    .Skip((pageIndex - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync(cancellationToken);

                // Lấy giá FeaturePricing
                var (mobileMaintenancePrice, employeePrice, cloudPrice) =
                    await GetFeaturePricesAsync(cancellationToken);
                if (mobileMaintenancePrice == 0.0 || employeePrice == 0.0 || cloudPrice == 0.0)
                {
                    _logger.LogWarning(
                        "Thiếu FeaturePricing cho một hoặc nhiều FeatureType: MobileMaintenance, Employee, Cloud.");
                    return BaseListResponse<OrderResponse>.ErrorResult(
                        "Không thể tính giá hàng tháng vì thiếu thông tin FeaturePricing.");
                }

                // Ánh xạ với giá FeaturePricing
                var responses = orders.Select(order =>
                    _mapper.Map<OrderResponse>(order, opts =>
                    {
                        opts.Items["MobileMaintenancePrice"] = mobileMaintenancePrice;
                        opts.Items["EmployeePrice"] = employeePrice;
                        opts.Items["CloudPrice"] = cloudPrice;
                    })).ToList();

                return BaseListResponse<OrderResponse>.SuccessResult(
                    responses,
                    totalCount,
                    pageSize,
                    pageIndex
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi trong quá trình truy xuất danh sách đơn hàng.");
                return BaseListResponse<OrderResponse>.ErrorResult("Lỗi trong quá trình truy xuất danh sách đơn hàng.");
            }
        }

        public async Task<BaseResponse<Models.Responses.UserResponse.OrderResponse>> GetOrderDetails(Guid id)
        {
            try
            {
                var repository = _unitOfWork.GetRepositoryByEntity<Order>();
                var order = await repository.GetQueryable()
                    .AsSplitQuery()
                    .Include(o => o.OrderSubscriptions)
                    .ThenInclude(os => os.Subscription)
                    .Include(o => o.Payment)
                    .Include(o => o.Company)
                    .FirstOrDefaultAsync(o => o.Id == id);

                if (order == null)
                    return BaseResponse<Models.Responses.UserResponse.OrderResponse>
                        .ErrorResult("Không tìm thấy đơn hàng!");
                if (order.IsDeleted)
                    return BaseResponse<Models.Responses.UserResponse.OrderResponse>.ErrorResult("Đơn hàng đã bị xóa!");

                // Lấy giá FeaturePricing
                var (mobileMaintenancePrice, employeePrice, cloudPrice) = await GetFeaturePricesAsync();
                if (mobileMaintenancePrice == 0.0 || employeePrice == 0.0 || cloudPrice == 0.0)
                {
                    _logger.LogWarning(
                        "Thiếu FeaturePricing cho một hoặc nhiều FeatureType: MobileMaintenance, Employee, Cloud.");
                    return BaseResponse<Models.Responses.UserResponse.OrderResponse>.ErrorResult(
                        "Không thể tính giá hàng tháng vì thiếu thông tin FeaturePricing.");
                }

                // Ánh xạ với giá FeaturePricing
                var response = _mapper.Map<Models.Responses.UserResponse.OrderResponse>(order, opts =>
                {
                    opts.Items["MobileMaintenancePrice"] = mobileMaintenancePrice;
                    opts.Items["EmployeePrice"] = employeePrice;
                    opts.Items["CloudPrice"] = cloudPrice;
                });

                return BaseResponse<Models.Responses.UserResponse.OrderResponse>.SuccessResult(response,
                    "Đơn hàng được lấy thành công!");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi trong quá trình truy xuất chi tiết đơn hàng.");
                return BaseResponse<Models.Responses.UserResponse.OrderResponse>.ErrorResult(
                    "Lỗi trong quá trình truy xuất chi tiết đơn hàng.");
            }
        }

        public async Task<BaseListResponse<Models.Responses.UserResponse.OrderResponse>> GetOrders(
            int pageNumber,
            int pageSize,
            string sortBy,
            string sortDirection,
            string searchTerm)
        {
            try
            {
                var orderRepository = _unitOfWork.GetRepositoryByEntity<Order>();
                var query = orderRepository.GetQueryable();
                if (!string.IsNullOrWhiteSpace(searchTerm))
                    query = query.Where(o =>
                        o.Code.Contains(searchTerm) || o.ApplicationUser.PersonName.Contains(searchTerm) ||
                        o.OrderSubscriptions.Any(os => os.Subscription.SubscriptionName.Contains(searchTerm)));
                query = query.Where(o => o.IsDeleted == false);
                query = query.OrderByDescending(o => o.CreatedDate);
                query = query
                    .AsSplitQuery()
                    .Include(o => o.OrderSubscriptions)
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

                // Lấy giá FeaturePricing
                var (mobileMaintenancePrice, employeePrice, cloudPrice) = await GetFeaturePricesAsync();
                if (mobileMaintenancePrice == 0.0 || employeePrice == 0.0 || cloudPrice == 0.0)
                {
                    _logger.LogWarning(
                        "Thiếu FeaturePricing cho một hoặc nhiều FeatureType: MobileMaintenance, Employee, Cloud.");
                    return BaseListResponse<Models.Responses.UserResponse.OrderResponse>.ErrorResult(
                        "Không thể tính giá hàng tháng vì thiếu thông tin FeaturePricing.");
                }

                // Ánh xạ với giá FeaturePricing
                var mapOrders = orders.Select(order =>
                    _mapper.Map<Models.Responses.UserResponse.OrderResponse>(order, opts =>
                    {
                        opts.Items["MobileMaintenancePrice"] = mobileMaintenancePrice;
                        opts.Items["EmployeePrice"] = employeePrice;
                        opts.Items["CloudPrice"] = cloudPrice;
                    })).ToList();

                return BaseListResponse<Models.Responses.UserResponse.OrderResponse>.SuccessResult(
                    mapOrders,
                    totalCount,
                    pageSize,
                    pageNumber,
                    "Lấy đơn hàng thành công!"
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi trong quá trình truy xuất danh sách đơn hàng.");
                return BaseListResponse<Models.Responses.UserResponse.OrderResponse>.ErrorResult(
                    "Lỗi trong quá trình truy xuất danh sách đơn hàng.");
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

        private Guid GetCurrentUserId()
        {
            return Guid.Parse(UserHelper.GetCurrentUserId(_httpContextAccessor.HttpContext));
        }
    }
}