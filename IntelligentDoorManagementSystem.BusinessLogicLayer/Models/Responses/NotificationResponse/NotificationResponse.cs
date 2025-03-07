using DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.NotificationResponse;

public class NotificationResponse
{
    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public Guid OrganizationId { get; set; }
    public string CompanyName { get; set; }
    public NotificationType NotificationType { get; set; }
    public string Title { get; set; }
    public string Message { get; set; }
    public DateTime CreatedDate { get; set; }
    public bool IsRead { get; set; }
    public bool IsDismissed { get; set; }
}