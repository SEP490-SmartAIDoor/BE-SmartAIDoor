using AutoMapper;
using BusinessLogicLayer.Helpers;
using BusinessLogicLayer.Models.Requests.OrderRequest;
using BusinessLogicLayer.ServiceContracts;
using DataAccessLayer.Enums;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.NotificationResponse;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks.Interfaces;

namespace BusinessLogicLayer.Services;

public class NotificationService : INotificationService
{
    private readonly IEmailService _emailService;
    private readonly IDeviceService _deviceService;
    private readonly IOrderService _orderService;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ILogger<NotificationService> _logger;
    private readonly IMapper _mapper;
    private readonly IUnitOfWork _unitOfWork;

    public NotificationService(IUnitOfWork unitOfWork, IEmailService emailService, ILogger<NotificationService> logger,
        IMapper mapper, IHttpContextAccessor httpContextAccessor, IDeviceService deviceService,
        IOrderService orderService)
    {
        _unitOfWork = unitOfWork;
        _emailService = emailService;
        _deviceService = deviceService;
        _orderService = orderService;
        _logger = logger;
        _mapper = mapper;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task CheckSubscriptionExpirationsAsync()
    {
        try
        {
            _logger.LogInformation("Starting subscription expiration check at {Time}", DateTime.Now);

            var orderRepo = _unitOfWork.GetRepositoryByEntity<Order>();
            var now = DateTime.Now;

            const int batchSize = 100;
            var skip = 0;
            var hasMore = true;

            while (hasMore)
            {
                var activeOrders = await orderRepo.GetQueryable()
                    .Include(o => o.ApplicationUser)
                    .Include(o => o.OrderSubscriptions)
                    .ThenInclude(os => os.Subscription)
                    .Where(o => o.OrderStatus == OrderStatus.COMPLETED && o.EndDate.HasValue)
                    .OrderBy(o => o.Id)
                    .Skip(skip)
                    .Take(batchSize)
                    .ToListAsync();

                if (activeOrders.Count == 0)
                {
                    hasMore = false;
                    continue;
                }

                foreach (var order in activeOrders) await ProcessOrderExpirationAsync(order, now);

                skip += batchSize;
            }

            await _unitOfWork.SaveChangesAsync();
            _logger.LogInformation("Completed subscription expiration check at {Time}", DateTime.Now);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while checking subscription expirations");
        }
    }

    public async Task MarkAllNotificationsAsDismissedAsync()
    {
        try
        {
            var userId = GetCurrentUserId();
            var notificationRepo = _unitOfWork.GetRepositoryByEntity<Notification>();

            var notifications = await notificationRepo.GetQueryable()
                .Where(n => n.UserId == userId && !n.IsDeleted && !n.IsDismissed)
                .ToListAsync();

            if (notifications == null || notifications.Count == 0)
            {
                _logger.LogWarning("No notifications to dismiss for user {UserId}.", userId);
                return;
            }

            foreach (var noti in notifications) noti.IsDismissed = true;

            notificationRepo.UpdateRange(notifications);
            await _unitOfWork.SaveChangesAsync();

            _logger.LogInformation("Dismissed {Count} notifications for User {UserId}.", notifications.Count, userId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error dismissing all notifications for user.");
            throw;
        }
    }

    public async Task MarkNotificationAsReadAsync(Guid notificationId)
    {
        try
        {
            var userId = GetCurrentUserId();
            var notificationRepo = _unitOfWork.GetRepositoryByEntity<Notification>();
            var notification = await notificationRepo.GetQueryable()
                .FirstOrDefaultAsync(n => n.Id == notificationId);

            if (notification == null)
            {
                _logger.LogWarning("Notification {NotificationId} not found.", notificationId);
                return;
            }

            if (notification.UserId != userId)
            {
                _logger.LogWarning(
                    "User {UserId} attempted to mark notification {NotificationId} as read, but it does not belong to them.",
                    userId, notificationId);
                return;
            }

            notification.IsRead = true;
            await notificationRepo.UpdateAsync(notification);
            await _unitOfWork.SaveChangesAsync();

            _logger.LogInformation("Notification {NotificationId} marked as read for User {UserId}.", notificationId,
                userId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error marking notification {NotificationId} as read.", notificationId);
            throw;
        }
    }

    public async Task<BaseListResponse<NotificationResponse>> GetAllNotificationsAsync(int pageIndex = 1,
        int pageSize = 10, string searchTerm = null)
    {
        var userId = GetCurrentUserId();
        var notificationRepo = _unitOfWork.GetRepositoryByEntity<Notification>();

        var query = notificationRepo.GetQueryable()
            .Include(n => n.User)
            .ThenInclude(u => u.Organizations)
            .ThenInclude(org => org.Companies)
            .Where(n => n.UserId == userId && n.IsDeleted == false);

        if (!string.IsNullOrEmpty(searchTerm))
            query = query.Where(n => n.Title.Contains(searchTerm) || n.Message.Contains(searchTerm));

        var unreadCount = await query.Where(n => !n.IsRead).CountAsync();

        var data = await query
            .OrderByDescending(n => n.CreatedDate)
            .Skip((pageIndex - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var items = _mapper.Map<List<NotificationResponse>>(data);

        return BaseListResponse<NotificationResponse>.SuccessResult(
            items,
            unreadCount,
            pageSize,
            pageIndex,
            "Lấy danh sách notification thành công"
        );
    }

    public async Task<BaseListResponse<NotificationResponse>> GetPopUpNotificationsAsync()
    {
        var userId = GetCurrentUserId();
        var notificationRepo = _unitOfWork.GetRepositoryByEntity<Notification>();

        var data = await notificationRepo.GetQueryable()
            .Include(n => n.User)
            .ThenInclude(u => u.Organizations)
            .ThenInclude(org => org.Companies)
            .Where(n => n.UserId == userId && !n.IsDeleted && !n.IsDismissed)
            .OrderByDescending(n => n.CreatedDate)
            .ToListAsync();

        var items = _mapper.Map<List<NotificationResponse>>(data);

        return BaseListResponse<NotificationResponse>.SuccessResult(
            items,
            items.Count,
            items.Count,
            1,
            "Lấy danh sách notification pop-up thành công"
        );
    }

    private async Task ProcessOrderExpirationAsync(Order order, DateTime now)
    {
        try
        {
            var currentUserId = GetCurrentUserId();
            var orderRepo = _unitOfWork.GetRepositoryByEntity<Order>();
            var companyRepo = _unitOfWork.GetRepositoryByEntity<Company>();
            if (!order.EndDate.HasValue)
                return;

            var company = await companyRepo.GetQueryable()
                .Include(c => c.Organization)
                .FirstOrDefaultAsync(c => c.Id == order.CompanyId);

            if (company == null)
            {
                _logger.LogWarning("Company (Id={CompanyId}) not found for Order {OrderId}", order.CompanyId, order.Id);
                return;
            }

            var companyName = company.CompanyName;

            var daysRemaining = (order.EndDate.Value - now).TotalDays;
            var notificationRepo = _unitOfWork.GetRepositoryByEntity<Notification>();

            var daysLeft = (order.EndDate.Value.Date - now.Date).TotalDays;
            if (daysLeft > 0 && (
                    (daysLeft >= 6.5 && daysLeft <= 7.5) ||
                    (daysLeft >= 2.5 && daysLeft <= 3.5)))
            {
                var roundedDays = (int)Math.Round(daysLeft);
                // Check if we've already sent a notification for this timeframe in the last 24 hours
                var notificationAlreadySent = await notificationRepo.GetQueryable()
                    .AnyAsync(n => n.UserId == order.UserID
                                   && n.NotificationType == NotificationType.SubscriptionExpiringSoon
                                   && n.OrderId == order.Id
                                   && n.CreatedDate > now.AddHours(-24));

                if (!notificationAlreadySent)
                {
                    var subscriptionNames = string.Join(", ",
                        order.OrderSubscriptions.Select(os => os.Subscription.SubscriptionName));
                    var subscriptionId = order.OrderSubscriptions.Select(os => os.SubscriptionId).ToList();
                    var renewOrderRequest = new OrderRequest
                    {
                        SubscriptionIDs = subscriptionId,
                        CompanyId = order.CompanyId,
                        UserID = currentUserId
                    };
                    var newOrderResponse = await _orderService.CreateAsync(renewOrderRequest);
                    Guid? newOrderId = null;
                    
                    if (newOrderResponse.Success && newOrderResponse.Data != null)
                    {
                        newOrderId = newOrderResponse.Data.Id;
                        _logger.LogInformation("Successfully created renewal Order {NewOrderId} for expiring Order {OldOrderId}", newOrderId, order.Id);
                    }
                    else
                    {
                        _logger.LogError("Failed to create renewal order for expiring Order {OldOrderId}. Reason: {Error}", order.Id, newOrderResponse.Message);
                    }

                    await CreateNotificationAsync(
                        order.ApplicationUser,
                        NotificationType.SubscriptionExpiringSoon,
                        $"Subscription sẽ hết hạn trong {roundedDays} ngày",
                        $"Gói dịch vụ {subscriptionNames} của bạn cho công ty {companyName} sẽ hết hạn vào {order.EndDate.Value:dd/MM/yyyy}. Vui lòng gia hạn để tránh gián đoạn dịch vụ.",
                        newOrderId
                    );

                    var emailSubject =
                        $"Thông báo: Subscription của bạn sẽ hết hạn trong {roundedDays} ngày";
                    var emailContent = await _emailService.GenerateExpirationEmailContentAsync(
                        order.ApplicationUser.PersonName,
                        subscriptionNames,
                        roundedDays,
                        order.EndDate.Value,
                        companyName,
                        newOrderId ?? order.Id
                    );

                    await _emailService.SendEmailsAsync(
                        order.ApplicationUser.Email,
                        emailSubject,
                        emailContent
                    );

                    _logger.LogInformation("Sent {Days}-day expiration notice for Order {OrderId} to User {UserId}",
                        Math.Floor(daysRemaining), order.Id, order.UserID);
                }
            }

            if (daysRemaining <= 0.5)
            {
                // Check if we've already sent an expiration notification in the last 24 hours
                var expirationNotificationSent = await notificationRepo.GetQueryable()
                    .AnyAsync(n => n.UserId == order.UserID
                                   && n.NotificationType == NotificationType.SubscriptionExpired
                                   && n.OrderId == order.Id
                                   && n.CreatedDate > now.AddHours(-24));

                if (!expirationNotificationSent)
                {
                    var subscriptionNames = string.Join(", ",
                        order.OrderSubscriptions.Select(os => os.Subscription.SubscriptionName));
                    var subscriptionId = order.OrderSubscriptions.Select(os => os.SubscriptionId).ToList();
                    var renewOrderRequest = new OrderRequest
                    {
                        SubscriptionIDs = subscriptionId,
                        CompanyId = order.CompanyId,
                        UserID = currentUserId
                    };
                    var newOrderResponse = await _orderService.CreateAsync(renewOrderRequest);
                    Guid? newOrderId = null;
                    
                    if (newOrderResponse.Success && newOrderResponse.Data != null)
                    {
                        newOrderId = newOrderResponse.Data.Id;
                        _logger.LogInformation("Successfully created renewal Order {NewOrderId} for expiring Order {OldOrderId}", newOrderId, order.Id);
                    }
                    else
                    {
                        _logger.LogError("Failed to create renewal order for expiring Order {OldOrderId}. Reason: {Error}", order.Id, newOrderResponse.Message);
                    }

                    await CreateNotificationAsync(
                        order.ApplicationUser,
                        NotificationType.SubscriptionExpired,
                        "Subscription đã hết hạn",
                        $"Gói dịch vụ {subscriptionNames} cho công ty {companyName} đã hết hạn. Các thiết bị và cửa sẽ bị vô hiệu hóa. Vui lòng gia hạn để tiếp tục sử dụng dịch vụ.",
                        newOrderId
                    );

                    var emailSubject = "THÔNG BÁO QUAN TRỌNG: Subscription của bạn đã hết hạn";
                    var emailContent = await _emailService.GenerateExpiredEmailContentAsync(
                        order.ApplicationUser.PersonName,
                        subscriptionNames,
                        order.EndDate.Value,
                        companyName,
                        newOrderId ?? order.Id
                    );

                    await _emailService.SendEmailsAsync(
                        order.ApplicationUser.Email,
                        emailSubject,
                        emailContent
                    );

                    _logger.LogInformation("Subscription expired for Order {OrderId}, User {UserId}",
                        order.Id, order.UserID);

                    order.OrderStatus = OrderStatus.CANCELLED;
                    await orderRepo.UpdateAsync(order);

                    await _deviceService.DisableDevicesAndGatesAsync(order);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing expiration for Order {OrderId}", order.Id);
        }
    }

    public async Task<bool> SendNotificationAsync(Guid userId, NotificationType type, string title, string message, Guid? relatedEntityId = null)
    {
        try
        {
            var notificationRepository = _unitOfWork.GetRepositoryByEntity<Notification>();

            var notification = new Notification
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                OrderId = relatedEntityId, // Sử dụng OrderId cho trường hợp general purpose
                NotificationType = type,
                Title = title,
                Message = message,
                IsRead = false,
                IsDismissed = false,
                CreatedDate = DateTime.Now,
                IsDeleted = false
            };

            await notificationRepository.AddAsync(notification);
            await _unitOfWork.SaveChangesAsync();

            _logger.LogInformation($"Notification sent to user {userId}: {title}");
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Failed to send notification to user {userId}");
            return false;
        }
    }

    public async Task<bool> SendTrainingSuccessNotificationAsync(Guid companyId, Guid modelId, int faceCount, int employeeCount)
    {
        try
        {
            // Tìm chủ sở hữu của công ty
            var company = await _unitOfWork.GetRepositoryByEntity<Company>().GetQueryable()
                .Include(c => c.Organization)
                .FirstOrDefaultAsync(c => c.Id == companyId && !c.IsDeleted);

            if (company == null)
            {
                _logger.LogWarning($"Company not found for ID: {companyId}");
                return false;
            }

            Guid ownerId = company.Organization.UserID;

            string title = "Đào tạo AI thành công";
            string message = $"Mô hình nhận diện khuôn mặt cho {company.CompanyName} đã được đào tạo thành công. " +
                            $"Đã đào tạo {faceCount} khuôn mặt từ {employeeCount} nhân viên.";

            return await SendNotificationAsync(ownerId, NotificationType.General, title, message, modelId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Failed to send training success notification for company {companyId}");
            return false;
        }
    }

    public async Task<bool> SendTrainingPartialSuccessNotificationAsync(Guid companyId, Guid modelId, int successCount, int failedCount, List<string> failedEmployees)
    {
        try
        {
            // Tìm chủ sở hữu của công ty
            var company = await _unitOfWork.GetRepositoryByEntity<Company>().GetQueryable()
                .Include(c => c.Organization)
                .FirstOrDefaultAsync(c => c.Id == companyId && !c.IsDeleted);

            if (company == null)
            {
                _logger.LogWarning($"Company not found for ID: {companyId}");
                return false;
            }

            Guid ownerId = company.Organization.UserID;

            string title = "Đào tạo AI thành công một phần";
            string message = $"Mô hình nhận diện khuôn mặt cho {company.CompanyName} đã được đào tạo thành công một phần. " +
                           $"Đã đào tạo thành công {successCount} nhân viên, nhưng {failedCount} nhân viên không thể đào tạo. ";

            if (failedEmployees.Count > 0)
            {
                message += $"Nhân viên gặp vấn đề: {string.Join(", ", failedEmployees.Take(5))}";
                if (failedEmployees.Count > 5)
                {
                    message += $" và {failedEmployees.Count - 5} người khác. ";
                }
                message += "Một số khuôn mặt có thể không được phát hiện, bạn vui lòng kiểm tra lại và thử lại với hình ảnh chất lượng tốt hơn.";
            }

            return await SendNotificationAsync(ownerId, NotificationType.General, title, message, modelId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Failed to send training partial success notification for company {companyId}");
            return false;
        }
    }

    public async Task<bool> SendTrainingFailedNotificationAsync(Guid companyId, string errorMessage)
    {
        try
        {
            // Tìm chủ sở hữu của công ty
            var company = await _unitOfWork.GetRepositoryByEntity<Company>().GetQueryable()
                .Include(c => c.Organization)
                .FirstOrDefaultAsync(c => c.Id == companyId && !c.IsDeleted);

            if (company == null)
            {
                _logger.LogWarning($"Company not found for ID: {companyId}");
                return false;
            }

            Guid ownerId = company.Organization.UserID;

            // Làm sạch thông báo lỗi (loại bỏ các chi tiết kỹ thuật)
            string cleanedErrorMessage = errorMessage;
            if (errorMessage.Contains("không phát hiện khuôn mặt") || errorMessage.Contains("no face detected"))
            {
                cleanedErrorMessage = "Không thể phát hiện khuôn mặt trong một số hình ảnh.";
            }
            else if (errorMessage.Length > 100)
            {
                cleanedErrorMessage = errorMessage.Substring(0, 100) + "...";
            }

            string title = "Đào tạo AI thất bại";
            string message = $"Mô hình nhận diện khuôn mặt cho {company.CompanyName} không thể được đào tạo. " +
                            $"Lỗi: {cleanedErrorMessage}. " +
                            "Vui lòng kiểm tra lại dữ liệu đầu vào và thử lại sau.";

            return await SendNotificationAsync(ownerId, NotificationType.General, title, message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Failed to send training failed notification for company {companyId}");
            return false;
        }
    }

    public async Task<bool> SendModelDeployedNotificationAsync(Guid companyId, Guid modelId)
    {
        try
        {
            // Tìm chủ sở hữu của công ty
            var company = await _unitOfWork.GetRepositoryByEntity<Company>().GetQueryable()
                .Include(c => c.Organization)
                .FirstOrDefaultAsync(c => c.Id == companyId && !c.IsDeleted);

            if (company == null)
            {
                _logger.LogWarning($"Company not found for ID: {companyId}");
                return false;
            }

            Guid ownerId = company.Organization.UserID;

            string title = "Mô hình AI đã được triển khai";
            string message = $"Mô hình nhận diện khuôn mặt cho {company.CompanyName} đã được triển khai thành công " +
                            "và sẵn sàng sử dụng trên các thiết bị.";

            return await SendNotificationAsync(ownerId, NotificationType.General, title, message, modelId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Failed to send model deployed notification for company {companyId}");
            return false;
        }
    }

    public async Task<bool> SendAITrainingErrorToAdminAsync(string errorMessage, Guid? companyId = null)
    {
        try
        {
            // Tìm người dùng Admin
            var adminRole = await _unitOfWork.GetRepositoryByEntity<Role>().GetQueryable()
                .FirstOrDefaultAsync(r => r.RoleName == "ADMIN");

            if (adminRole == null)
            {
                _logger.LogError("Admin role not found");
                return false;
            }

            var adminUser = await _unitOfWork.GetRepositoryByEntity<ApplicationUser>().GetQueryable()
                .FirstOrDefaultAsync(u => u.UserRoles.Any(ur => ur.RoleID == adminRole.Id));

            if (adminUser == null)
            {
                _logger.LogError("No admin user found");
                return false;
            }

            // Làm sạch thông báo lỗi
            string cleanedErrorMessage = errorMessage.Length > 200
                ? errorMessage.Substring(0, 200) + "..."
                : errorMessage;

            string title = "Lỗi Đào Tạo Mô Hình AI";
            string message = "Đã xảy ra lỗi trong quá trình đào tạo mô hình AI: " + cleanedErrorMessage;

            // Nếu có companyId, thêm thông tin công ty vào thông báo
            if (companyId.HasValue)
            {
                var company = await _unitOfWork.GetRepositoryByEntity<Company>().GetQueryable()
                    .FirstOrDefaultAsync(c => c.Id == companyId.Value);

                if (company != null)
                {
                    message += $"\nCông ty: {company.CompanyName}";
                }
            }

            var notificationRepository = _unitOfWork.GetRepositoryByEntity<Notification>();

            var notification = new Notification
            {
                Id = Guid.NewGuid(),
                UserId = adminUser.Id,
                NotificationType = NotificationType.General,
                Title = title,
                Message = message,
                IsRead = false,
                IsDismissed = true,
                CreatedDate = DateTime.Now,
                IsDeleted = false,
                EndDate = DateTime.Now.AddDays(30) // Thông báo tồn tại trong 30 ngày
            };

            await notificationRepository.AddAsync(notification);
            await _unitOfWork.SaveChangesAsync();

            _logger.LogInformation($"AI Training Error Notification sent to admin user {adminUser.Id}");
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send AI training error notification to admin");
            return false;
        }
    }

    private async Task CreateNotificationAsync(ApplicationUser user, NotificationType notificationType, string title,
        string message, Guid? orderId = null)
    {
        var notificationRepo = _unitOfWork.GetRepositoryByEntity<Notification>();

        var notification = new Notification
        {
            UserId = user.Id,
            OrderId = orderId,
            NotificationType = notificationType,
            Title = title,
            Message = message,
            CreatedDate = DateTime.Now,
            IsRead = false,
            EndDate = notificationType == NotificationType.SubscriptionExpiringSoon
                ? DateTime.Now.AddDays(8)
                : DateTime.Now.AddDays(30)
        };

        await notificationRepo.AddAsync(notification);
        await _unitOfWork.SaveChangesAsync();
    }

    private Guid GetCurrentUserId()
    {
        return Guid.Parse(UserHelper.GetCurrentUserId(_httpContextAccessor.HttpContext));
    }
}