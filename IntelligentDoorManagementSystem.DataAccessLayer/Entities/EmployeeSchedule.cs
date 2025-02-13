using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

public class EmployeeSchedule : BaseEntity
{
    public Guid EmployeeID { get; set; }
    public DateTime Timestamp { get; set; }
    public double WorkingHours { get; set; }
    public ScheduleType ScheduleType { get; set; }

    public virtual Employee Employee { get; set; }
    public virtual ICollection<EmployeeScheduleAssigment> EmployeeScheduleAssigments { get; set; }
}