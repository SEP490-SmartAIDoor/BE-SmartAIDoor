using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.EmployeeResponse;

public class EmployeeDetailResponse
{
    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public string EmployeeName { get; set; }
    public string EmployeeEmail { get; set; }
    public string EmployeeLoginCode { get; set; }
    public string PhoneNumber { get; set; }
    public EmployeeStatus Status { get; set; }
    public EmployeePosition Position { get; set; }
    public IEnumerable<EmployeeFaceResponse> EmployeeFaces { get; set; }
    public IEnumerable<EmployeeScheduleResponse.EmployeeScheduleResponse> EmployeeSchedules { get; set; }
    public IEnumerable<EmployeeAccessLogResponse> AccessLogs { get; set; }
}