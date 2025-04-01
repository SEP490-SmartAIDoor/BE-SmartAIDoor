namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.DTO;

public class SubscriptionRequestDto
{
    public int Id { get; set; }
    public string FullName { get; set; }
    public string OrganizationName { get; set; }
    public string CompanyName { get; set; }
    public string Email { get; set; }
    public string Address { get; set; }
    public string PhoneNumber { get; set; }
    public string Note { get; set; }
    public int DeviceCount { get; set; }
    public int EmployeeCount { get; set; }
    public string CreatedDate { get; set; }
    
    public int DurationMonths { get; set; }
    public string Status { get; set; }
}