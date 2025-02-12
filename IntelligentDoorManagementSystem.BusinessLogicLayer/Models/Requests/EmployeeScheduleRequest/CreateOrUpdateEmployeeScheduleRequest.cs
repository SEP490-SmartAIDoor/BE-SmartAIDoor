using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace BusinessLogicLayer.Models.Requests;

public class CreateOrUpdateEmployeeScheduleRequest : BaseRequest
{
    public Guid EmployeeID { get; set; }
    public Guid TimeSlotID { get; set; }
    public DateTime Timestamp { get; set; }
    public double WorkingHours { get; set; }
    public ScheduleType ScheduleType { get; set; }
}