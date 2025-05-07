using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.EmployeeResponse;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace BusinessLogicLayer.Models.Responses.AccessLogResponse;

public class AccessLogResponse
{
    public Guid Id { get; set; }
    public Guid GateID { get; set; }
    public Guid CompanyId { get; set; }
    public Guid? EmployeeID { get; set; }
    public Guid? TimeSlotID { get; set; }
    public string? RoomName { get; set; }
    public string? GateName { get; set; }
    public bool AccessGranted { get; set; }
    public AccessType AccessType { get; set; }
    public DateTime Timestamp { get; set; }
    public EmployeeResponseModel Employee { get; set; }
}