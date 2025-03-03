using DataAccessLayer.Enums;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

public class Notification : BaseEntity
{
    public Guid UserId { get; set; }               
    public NotificationType NotificationType { get; set; }
    public string Title { get; set; }              
    public string Message { get; set; }           
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public bool IsRead { get; set; } = false;
    public bool IsDismissed { get; set; } = false;
    public virtual ApplicationUser User { get; set; }
}