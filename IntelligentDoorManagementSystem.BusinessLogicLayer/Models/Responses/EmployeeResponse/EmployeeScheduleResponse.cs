using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.EmployeeResponse;

public class EmployeeScheduleResponse
{
    public Guid EmployeeID { get; set; }
    public DateTime Timestamp { get; set; }
    public double WorkingHours { get; set; }
    public ScheduleType ScheduleType { get; set; }
}