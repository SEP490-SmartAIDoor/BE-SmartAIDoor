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
    private readonly ILogger<NotificationService> _logger;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public NotificationService(IUnitOfWork unitOfWork, IEmailService emailService, ILogger<NotificationService> logger, IMapper mapper, IHttpContextAccessor httpContextAccessor)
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
            
            foreach (var noti in notifications)
            {
                noti.IsDismissed = true;
            }
            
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
                _logger.LogWarning("User {UserId} attempted to mark notification {NotificationId} as read, but it does not belong to them.", userId, notificationId);
                return;
            }

            notification.IsRead = true;
            await notificationRepo.UpdateAsync(notification);
            await _unitOfWork.SaveChangesAsync();

            _logger.LogInformation("Notification {NotificationId} marked as read for User {UserId}.", notificationId, userId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error marking notification {NotificationId} as read.", notificationId);
            throw;
        }
    }


    public async Task<BaseListResponse<NotificationResponse>> GetAllNotificationsAsync( int pageIndex = 1, int pageSize = 10, string searchTerm = null)
    {
        var userId = GetCurrentUserId();
        var notificationRepo = _unitOfWork.GetRepositoryByEntity<Notification>();

        var query = notificationRepo.GetQueryable()
            .Where(n => n.UserId == userId && n.IsDeleted == false);

        if (!string.IsNullOrEmpty(searchTerm))
        {
            query = query.Where(n => n.Title.Contains(searchTerm) || n.Message.Contains(searchTerm));
        }

        var unreadCount = await query.Where(n => !n.IsRead).CountAsync();

        var data = await query
            .OrderByDescending(n => n.CreatedDate)
            .Skip((pageIndex - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var items = _mapper.Map<List<NotificationResponse>>(data);

        return BaseListResponse<NotificationResponse>.SuccessResult(
            data: items,
            totalCount: unreadCount,
            pageSize: pageSize,
            currentPage: pageIndex,
            message: "Lấy danh sách notification thành công"
        );
    }

    public async Task<BaseListResponse<NotificationResponse>> GetPopUpNotificationsAsync()
    {
        var userId = GetCurrentUserId();
        var notificationRepo = _unitOfWork.GetRepositoryByEntity<Notification>();

        var data = await notificationRepo.GetQueryable()
            .Where(n => n.UserId == userId && !n.IsDeleted && !n.IsDismissed)
            .OrderByDescending(n => n.CreatedDate)
            .ToListAsync();

        var items = _mapper.Map<List<NotificationResponse>>(data);

        return BaseListResponse<NotificationResponse>.SuccessResult(
            data: items,
            totalCount: items.Count,
            pageSize: items.Count,
            currentPage: 1,
            message: "Lấy danh sách notification pop-up thành công"
        );
    }


    private async Task ProcessOrderExpirationAsync(Order order, DateTime now)
    {
        try
        {
            var orderRepo = _unitOfWork.GetRepositoryByEntity<Order>();
            if (!order.EndDate.HasValue)
                return;

            var daysRemaining = (order.EndDate.Value - now).TotalDays;
            var notificationRepo = _unitOfWork.GetRepositoryByEntity<Notification>();

            // Check if it's exactly 7 or 3 days before expiration (using a more reliable day-based check)
            var daysLeft = (order.EndDate.Value.Date - now.Date).TotalDays;
            if (daysLeft > 0 && (
                    (daysLeft >= 6.5 && daysLeft <= 7.5) || 
                    (daysLeft >= 2.5 && daysLeft <= 3.5)))
            {
                int roundedDays = (int)Math.Round(daysLeft);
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
                        $"Subscription sẽ hết hạn trong {Math.Floor(daysRemaining):F0} ngày",
                        $"Gói dịch vụ {subscriptionNames} của bạn sẽ hết hạn vào {order.EndDate.Value:dd/MM/yyyy}. Vui lòng gia hạn để tránh gián đoạn dịch vụ."
                    );
                    
                    var emailSubject =
                        $"Thông báo: Subscription của bạn sẽ hết hạn trong {Math.Floor(daysRemaining):F0} ngày";
                    var emailContent = GenerateExpirationEmailContent(
                        order.ApplicationUser.PersonName,
                        subscriptionNames,
                        (int)Math.Floor(daysRemaining),
                        order.EndDate.Value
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
            
            if (daysRemaining <= 0)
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
                        $"Gói dịch vụ {subscriptionNames} của bạn đã hết hạn. Các thiết bị và cửa sẽ bị vô hiệu hóa. Vui lòng gia hạn để tiếp tục sử dụng dịch vụ."
                    );
                    
                    var emailSubject = "THÔNG BÁO QUAN TRỌNG: Subscription của bạn đã hết hạn";
                    var emailContent = GenerateExpiredEmailContent(
                        order.ApplicationUser.PersonName,
                        subscriptionNames,
                        order.EndDate.Value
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
    }

    private async Task DisableDevicesAndGatesAsync(Order order)
    {
        try
        {
            await _unitOfWork.ExecuteInTransactionAsync(async () =>
            {
                var companyRepo = _unitOfWork.GetRepositoryByEntity<Company>();
                var roomRepo = _unitOfWork.GetRepositoryByEntity<Room>();
                var gateRepo = _unitOfWork.GetRepositoryByEntity<Gate>();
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
                    .Include(r => r.Gates)
                    .Where(r => r.LocationID == location.Id)
                    .ToListAsync();

                var gates = rooms.SelectMany(r => r.Gates).ToList();

                // Set gates to inactive but don't mark as deleted
                foreach (var gate in gates)
                {
                    gate.Status = GateStatus.INACTIVE;
                    await gateRepo.UpdateAsync(gate);
                    _logger.LogInformation("Deactivated Gate {GateId}", gate.Id);
                }

                var gateIds = gates.Select(g => g.Id).Distinct().ToList();

                var devices = await deviceRepo.GetQueryable()
                    .Where(d => d.DeviceAssignments.Any(da => gateIds.Contains(da.GateID)))
                    .ToListAsync();
                
                foreach (var device in devices)
                {
                    device.Status = DeviceStatus.INACTIVE;
                    await deviceRepo.UpdateAsync(device);
                    _logger.LogInformation("Deactivated Device {DeviceId}", device.Id);
                }

                _logger.LogInformation("Successfully disabled devices and gates for Company {CompanyId}", company.Id);
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error disabling devices and gates for Order {OrderId}", order.Id);
            throw;
        }
    }
    
    private Guid GetCurrentUserId()
    {
        return Guid.Parse(UserHelper.GetCurrentUserId(_httpContextAccessor.HttpContext));
    }

    private string GenerateExpirationEmailContent(string userName, string subscriptionNames, int daysRemaining,
        DateTime expirationDate)
    {
        return $@"
        <html>
        <head>
            <style>
                body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
                .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
                .header {{ background-color: #f8f9fa; padding: 20px; text-align: center; }}
                .content {{ padding: 20px; }}
                .footer {{ background-color: #f8f9fa; padding: 10px; text-align: center; font-size: 12px; }}
                .warning {{ color: #e67e22; font-weight: bold; }}
                .button {{ background-color: #4CAF50; color: white; padding: 10px 15px; text-decoration: none; border-radius: 4px; }}
            </style>
        </head>
        <body>
            <div class='container'>
                <div class='header'>
                    <h2>Thông Báo Dịch Vụ SmartGuard AI</h2>
                </div>
                <div class='content'>
                    <p>Xin chào {userName},</p>
                    <p>Chúng tôi xin thông báo rằng gói dịch vụ <strong>{subscriptionNames}</strong> của bạn sẽ hết hạn trong <span class='warning'>{daysRemaining} ngày</span> (vào ngày {expirationDate:dd/MM/yyyy}).</p>
                    <p>Để đảm bảo dịch vụ được liên tục và không bị gián đoạn, vui lòng gia hạn gói dịch vụ của bạn trước ngày hết hạn.</p>
                    <p>Khi gói dịch vụ hết hạn:</p>
                    <ul>
                        <li>Tất cả các thiết bị sẽ ngừng hoạt động</li>
                        <li>Tất cả các cửa sẽ bị vô hiệu hóa</li>
                        <li>Hệ thống an ninh của bạn sẽ không còn được duy trì</li>
                    </ul>
                    <p style='text-align: center; margin-top: 30px;'>
                        <a href='https://smartguardai.com/renew' class='button'>Gia Hạn Ngay</a>
                    </p>
                </div>
                <div class='footer'>
                    <p>Đây là email tự động, vui lòng không trả lời. Nếu bạn cần hỗ trợ, vui lòng liên hệ với bộ phận chăm sóc khách hàng.</p>
                    <p>&copy; 2025 SmartGuard AI Office Access. All rights reserved.</p>
                </div>
            </div>
        </body>
        </html>";
    }

    private string GenerateExpiredEmailContent(string userName, string subscriptionNames, DateTime expirationDate)
    {
        return $@"
        <html>
        <head>
            <style>
                body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
                .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
                .header {{ background-color: #f8f9fa; padding: 20px; text-align: center; }}
                .content {{ padding: 20px; }}
                .footer {{ background-color: #f8f9fa; padding: 10px; text-align: center; font-size: 12px; }}
                .alert {{ color: #e74c3c; font-weight: bold; }}
                .button {{ background-color: #4CAF50; color: white; padding: 10px 15px; text-decoration: none; border-radius: 4px; }}
            </style>
        </head>
        <body>
            <div class='container'>
                <div class='header'>
                    <h2>THÔNG BÁO QUAN TRỌNG: Dịch Vụ Đã Hết Hạn</h2>
                </div>
                <div class='content'>
                    <p>Xin chào {userName},</p>
                    <p><span class='alert'>Gói dịch vụ <strong>{subscriptionNames}</strong> của bạn đã hết hạn vào ngày {expirationDate:dd/MM/yyyy}.</span></p>
                    <p>Hệ thống đã tự động vô hiệu hóa các thiết bị và cửa ra vào trong hệ thống của bạn.</p>
                    <p>Để khôi phục dịch vụ và kích hoạt lại hệ thống:</p>
                    <ol>
                        <li>Đăng nhập vào tài khoản của bạn</li>
                        <li>Chọn gói gia hạn phù hợp</li>
                        <li>Hoàn tất thanh toán</li>
                    </ol>
                    <p>Sau khi gia hạn thành công, hệ thống sẽ tự động kích hoạt lại các thiết bị và cửa ra vào.</p>
                    <p style='text-align: center; margin-top: 30px;'>
                        <a href='https://smartguardai.com/renew' class='button'>Gia Hạn Ngay</a>
                    </p>
                </div>
                <div class='footer'>
                    <p>Đây là email tự động, vui lòng không trả lời. Nếu bạn cần hỗ trợ, vui lòng liên hệ với bộ phận chăm sóc khách hàng.</p>
                    <p>&copy; 2025 SmartGuard AI Office Access. All rights reserved.</p>
                </div>
            </div>
        </body>
        </html>";
    }
}