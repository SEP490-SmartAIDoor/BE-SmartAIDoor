using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace BusinessLogicLayer.Models.Requests;

public class CreateOrUpdateEmployeeScheduleRequest : BaseRequest
{
    public Guid? ScheduleID { get; set; }
    public List<Guid> EmployeeIds { get; set; }
    public DateTime Timestamp { get; set; }
    public double WorkingHours { get; set; }
    public ScheduleType ScheduleType { get; set; }
    public List<TimeSlotRequest.TimeSlotRequest> TimeSlots { get; set; }
}