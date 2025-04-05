using DataAccessLayer.Enums;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.NotificationResponse;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace BusinessLogicLayer.ServiceContracts;

public interface INotificationService
{
    Task CheckSubscriptionExpirationsAsync();
    Task MarkAllNotificationsAsDismissedAsync();
    Task MarkNotificationAsReadAsync(Guid notificationId);

    Task<BaseListResponse<NotificationResponse>> GetAllNotificationsAsync(int pageIndex = 1, int pageSize = 10,
        string searchTerm = null);

    Task<BaseListResponse<NotificationResponse>> GetPopUpNotificationsAsync();
}