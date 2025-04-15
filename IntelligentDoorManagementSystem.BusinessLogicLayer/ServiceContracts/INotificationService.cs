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
    Task<bool> SendNotificationAsync(Guid userId, NotificationType type, string title, string message, Guid? relatedEntityId = null);
    Task<bool> SendTrainingSuccessNotificationAsync(Guid companyId, Guid modelId, int faceCount, int employeeCount);
    Task<bool> SendTrainingPartialSuccessNotificationAsync(Guid companyId, Guid modelId, int successCount, int failedCount, List<string> failedEmployees);
    Task<bool> SendTrainingFailedNotificationAsync(Guid companyId, string errorMessage);
    Task<bool> SendModelDeployedNotificationAsync(Guid companyId, Guid modelId);
    Task<bool> SendAITrainingErrorToAdminAsync(string errorMessage, Guid? companyId = null);
}