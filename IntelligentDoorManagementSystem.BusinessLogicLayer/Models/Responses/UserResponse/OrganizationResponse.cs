namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.UserResponse;

public class OrganizationResponse
{
    public Guid Id { get; set; }
    public string OrganizationName { get; set; }
    public string Address { get; set; }
    public string Email { get; set; }
    public string PhoneNumber { get; set; }
    public string TaxCode { get; set; }
    public string Status { get; set; }
}