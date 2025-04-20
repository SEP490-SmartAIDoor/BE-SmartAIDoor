using DataAccessLayer.Enums;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

public class EmployeeSchedule : BaseEntity
{
    public Guid EmployeeID { get; set; }
    public Guid LocationID { get; set; }
    public DateTime Timestamp { get; set; }
    public string Title { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    public ScheduleType ScheduleType { get; set; }
    public ApprovalStatus? ApprovalStatus { get; set; }

    public virtual Employee Employee { get; set; }
    public virtual Location Location { get; set; }
}