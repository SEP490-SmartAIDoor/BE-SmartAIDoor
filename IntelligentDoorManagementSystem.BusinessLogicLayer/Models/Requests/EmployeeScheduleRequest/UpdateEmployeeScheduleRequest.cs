using DataAccessLayer.Enums;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace BusinessLogicLayer.Models.Requests;

public class UpdateEmployeeScheduleRequest : BaseRequest
{
    public DateTime Timestamp { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public string Title { get; set; }
    public ScheduleType ScheduleType { get; set; }
    public ApprovalStatus? ApprovalStatus { get; set; }
}