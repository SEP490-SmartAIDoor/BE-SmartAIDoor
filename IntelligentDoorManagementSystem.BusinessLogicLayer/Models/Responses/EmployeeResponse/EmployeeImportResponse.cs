namespace BusinessLogicLayer.Models.Responses.EmployeeResponse;

public class EmployeeImportResponse
{
    public int TotalRecords { get; set; }
    public int SuccessCount { get; set; }
    public int FailureCount { get; set; }
    public List<EmployeeImportResult> Results { get; set; } = new List<EmployeeImportResult>();
}