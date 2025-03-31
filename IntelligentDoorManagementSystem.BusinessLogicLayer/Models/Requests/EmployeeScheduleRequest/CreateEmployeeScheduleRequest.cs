using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace BusinessLogicLayer.Models.Requests;

public class CreateEmployeeScheduleRequest : BaseRequest
{
    public Guid EmployeeID { get; set; }
    public DateTime Timestamp { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public string Title { get; set; }
    public ScheduleType ScheduleType { get; set; }
}