using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.EmployeeResponse;

public class EmployeeAccessLogResponse
{
    public Guid GateID { get; set; }
    public Guid EmployeeFaceID { get; set; }
    public Guid? EmployeeID { get; set; }
    public Guid? TimeSlotID { get; set; }
    public string? GateName { get; set; }
    public string? RoomName { get; set; }
    public bool AccessGranted { get; set; }
    public AccessType AccessType { get; set; }
    public DateTime Timestamp { get; set; }
}