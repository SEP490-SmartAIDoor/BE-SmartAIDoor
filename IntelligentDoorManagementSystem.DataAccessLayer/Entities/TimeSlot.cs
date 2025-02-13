namespace SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

public class TimeSlot : BaseEntity
{
    public Guid LocationID { get; set; }
    public DayOfWeek DayOfWeek { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }

    public virtual Location Location { get; set; }
    public virtual ICollection<EmployeeScheduleAssigment> EmployeeScheduleAssigments { get; set; }
    public virtual ICollection<AccessLog> AccessLogs { get; set; }
}
