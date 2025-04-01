using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace BusinessLogicLayer.Models.Responses.EmployeeResponse;

public class EmployeeImportResult
{
    public Guid? Id { get; set; }
    public string EmployeeName { get; set; }
    public string EmployeeEmail { get; set; }
    public bool Success { get; set; }
    public string ErrorMessage { get; set; }
    public Guid? CompanyId { get; set; }
    public string PhoneNumber { get; set; }
    public EmployeeStatus? Status { get; set; }
    public EmployeePosition? Position { get; set; }
}