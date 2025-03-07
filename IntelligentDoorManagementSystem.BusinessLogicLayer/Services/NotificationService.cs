using AutoMapper;
using BusinessLogicLayer.Helpers;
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
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ILogger<NotificationService> _logger;
    private readonly IMapper _mapper;
    private readonly IUnitOfWork _unitOfWork;

    public NotificationService(IUnitOfWork unitOfWork, IEmailService emailService, ILogger<NotificationService> logger,
        IMapper mapper, IHttpContextAccessor httpContextAccessor)
    {
        _unitOfWork = unitOfWork;
        _emailService = emailService;
        _logger = logger;
        _mapper = mapper;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task CheckSubscriptionExpirationsAsync()
    {
        try
        {
            _logger.LogInformation("Starting subscription expiration check at {Time}", DateTime.UtcNow);

            var orderRepo = _unitOfWork.GetRepositoryByEntity<Order>();
            var now = DateTime.UtcNow;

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
            _logger.LogInformation("Completed subscription expiration check at {Time}", DateTime.UtcNow);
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
            var organizationId = company.OrganizationID;
            var companyId = company.Id;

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
                    .AnyAsync(n => n.UserId == order.UserID &&
                                   n.NotificationType == NotificationType.SubscriptionExpiringSoon &&
                                   n.Message.Contains($"{roundedDays}") &&
                                   n.CreatedDate > now.AddHours(-24));

                if (!notificationAlreadySent)
                {
                    var subscriptionNames = string.Join(", ",
                        order.OrderSubscriptions.Select(os => os.Subscription.SubscriptionName));

                    await CreateNotificationAsync(
                        order.ApplicationUser,
                        NotificationType.SubscriptionExpiringSoon,
                        $"Subscription sẽ hết hạn trong {roundedDays} ngày",
                        $"Gói dịch vụ {subscriptionNames} của bạn cho công ty {companyName} sẽ hết hạn vào {order.EndDate.Value:dd/MM/yyyy}. Vui lòng gia hạn để tránh gián đoạn dịch vụ."
                    );

                    var emailSubject =
                        $"Thông báo: Subscription của bạn sẽ hết hạn trong {roundedDays} ngày";
                    var emailContent = GenerateExpirationEmailContent(
                        order.ApplicationUser.PersonName,
                        subscriptionNames,
                        roundedDays,
                        order.EndDate.Value,
                        companyName,
                        companyId,
                        organizationId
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
                    .AnyAsync(n => n.UserId == order.UserID &&
                                   n.NotificationType == NotificationType.SubscriptionExpired &&
                                   n.CreatedDate > now.AddHours(-24));

                if (!expirationNotificationSent)
                {
                    var subscriptionNames = string.Join(", ",
                        order.OrderSubscriptions.Select(os => os.Subscription.SubscriptionName));

                    await CreateNotificationAsync(
                        order.ApplicationUser,
                        NotificationType.SubscriptionExpired,
                        "Subscription đã hết hạn",
                        $"Gói dịch vụ {subscriptionNames} cho công ty {companyName} đã hết hạn. Các thiết bị và cửa sẽ bị vô hiệu hóa. Vui lòng gia hạn để tiếp tục sử dụng dịch vụ."
                    );

                    var emailSubject = "THÔNG BÁO QUAN TRỌNG: Subscription của bạn đã hết hạn";
                    var emailContent = GenerateExpiredEmailContent(
                        order.ApplicationUser.PersonName,
                        subscriptionNames,
                        order.EndDate.Value,
                        companyName,
                        companyId,
                        organizationId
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

                    await DisableDevicesAndGatesAsync(order);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing expiration for Order {OrderId}", order.Id);
        }
    }

    private async Task CreateNotificationAsync(ApplicationUser user, NotificationType notificationType, string title,
        string message)
    {
        var notificationRepo = _unitOfWork.GetRepositoryByEntity<Notification>();

        var notification = new Notification
        {
            UserId = user.Id,
            NotificationType = notificationType,
            Title = title,
            Message = message,
            CreatedDate = DateTime.UtcNow,
            IsRead = false,
            EndDate = notificationType == NotificationType.SubscriptionExpiringSoon
                ? DateTime.UtcNow.AddDays(8)
                : DateTime.UtcNow.AddDays(30)
        };

        await notificationRepo.AddAsync(notification);
        await _unitOfWork.SaveChangesAsync();
    }

    private async Task DisableDevicesAndGatesAsync(Order order)
    {
        try
        {
            await _unitOfWork.ExecuteInTransactionAsync(async () =>
            {
                var companyRepo = _unitOfWork.GetRepositoryByEntity<Company>();
                var roomRepo = _unitOfWork.GetRepositoryByEntity<Room>();
                var gateAssignmentRepo = _unitOfWork.GetRepositoryByEntity<GateAssignment>();
                var deviceRepo = _unitOfWork.GetRepositoryByEntity<Device>();

                var company = await companyRepo.GetQueryable()
                    .Include(c => c.Location)
                    .FirstOrDefaultAsync(c => c.Id == order.CompanyId);

                if (company == null)
                {
                    _logger.LogWarning("Company not found for Order {OrderId}", order.Id);
                    return;
                }

                var location = company.Location;
                if (location == null)
                {
                    _logger.LogWarning("Location not found for Company {CompanyId}", company.Id);
                    return;
                }

                var rooms = await roomRepo.GetQueryable()
                    .Include(r => r.GateAssignments)
                    .Where(r => r.LocationID == location.Id)
                    .ToListAsync();

                var gateIds = rooms.SelectMany(r => r.GateAssignments)
                    .Select(ga => ga.GateID)
                    .Distinct()
                    .ToList();

                foreach (var room in rooms)
                {
                    foreach (var gateAssignment in room.GateAssignments.ToList())
                    {
                        await gateAssignmentRepo.DeleteAsync(gateAssignment.Id);
                        _logger.LogInformation("Deleted Gate Assignment {GateAssignmentId} for Room {RoomId}",
                            gateAssignment.Id, room.Id);
                    }
                }

                await _unitOfWork.SaveChangesAsync();

                var devices = await deviceRepo.GetQueryable()
                    .Where(d => d.DeviceAssignments.Any(da => gateIds.Contains(da.GateID)))
                    .ToListAsync();

                foreach (var device in devices)
                {
                    device.Status = DeviceStatus.INACTIVE;
                    await deviceRepo.UpdateAsync(device);
                    _logger.LogInformation("Deactivated Device {DeviceId}", device.Id);
                }

                await _unitOfWork.SaveChangesAsync();

                _logger.LogInformation("Successfully disabled gate assignments and devices for Company {CompanyId}",
                    company.Id);
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error disabling devices and gate assignments for Order {OrderId}", order.Id);
            throw;
        }
    }

    private Guid GetCurrentUserId()
    {
        return Guid.Parse(UserHelper.GetCurrentUserId(_httpContextAccessor.HttpContext));
    }

    private string GetEmailTemplate(string templateFileName)
    {
        var templatePath = Path.Combine(Directory.GetCurrentDirectory(), "Templates", templateFileName);
        if (!File.Exists(templatePath))
        {
            _logger.LogError("Email template not found: {TemplatePath}", templatePath);
            throw new FileNotFoundException("Email template not found.", templatePath);
        }

        return File.ReadAllText(templatePath);
    }


    private string GenerateExpirationEmailContent(string userName, string subscriptionNames, int daysRemaining,
        DateTime expirationDate, string companyName, Guid companyId, Guid organizationId)
    {
        var template = GetEmailTemplate("ExpirationEmailTemplate.html");

        template = template.Replace("{UserName}", userName)
            .Replace("{SubscriptionNames}", subscriptionNames)
            .Replace("{DaysRemaining}", daysRemaining.ToString())
            .Replace("{ExpirationDate}", expirationDate.ToString("dd/MM/yyyy"))
            .Replace("{CompanyName}", companyName)
            .Replace("{CompanyId}", companyId.ToString())
            .Replace("{OrganizationId}", organizationId.ToString());

        return template;
    }

    private string GenerateExpiredEmailContent(string userName, string subscriptionNames,
        DateTime expirationDate, string companyName, Guid companyId, Guid organizationId)
    {
        var template = GetEmailTemplate("ExpiredEmailTemplate.html");
    
        template = template
            .Replace("{UserName}", userName)
            .Replace("{SubscriptionNames}", subscriptionNames)
            .Replace("{ExpirationDate}", expirationDate.ToString("dd/MM/yyyy"))
            .Replace("{CompanyName}", companyName)
            .Replace("{CompanyId}", companyId.ToString())
            .Replace("{OrganizationId}", organizationId.ToString());
    
        return template;
    }
}