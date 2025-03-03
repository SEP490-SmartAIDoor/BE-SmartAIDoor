using System.Text.Json.Serialization;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace BusinessLogicLayer.Models.Requests.AccessLogRequest;

public class AccessLogRequest
{
    public Guid GateID { get; set; }
    public Guid EmployeeFaceID { get; set; }
    public Guid? EmployeeID { get; set; }
    public bool AccessGranted { get; set; }
    public AccessType AccessType { get; set; }
}