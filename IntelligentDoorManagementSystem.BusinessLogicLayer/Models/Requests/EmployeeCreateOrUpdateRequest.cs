using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.EmployeeResponse;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace BusinessLogicLayer.Models.Requests;

public class EmployeeCreateOrUpdateRequest
{
    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public string EmployeeName { get; set; }
    public string EmployeeEmail { get; set; }
    public string PhoneNumber { get; set; }
    public EmployeeStatus Status { get; set; }
    public EmployeePosition Position { get; set; }
    public IEnumerable<EmployeeFaceResponse> EmployeeFaces { get; set; }
    public IEnumerable<EmployeeScheduleResponse> EmployeeSchedules { get; set; }
}