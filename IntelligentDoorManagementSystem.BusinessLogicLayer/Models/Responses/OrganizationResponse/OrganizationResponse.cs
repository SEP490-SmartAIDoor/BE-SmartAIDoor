using BusinessLogicLayer.Models.Responses.CompanyResponse;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.OrganizationResponse;

public class OrganizationResponse
{
    public Guid Id { get; set; }
    public string Code { get; set; }
    public Guid UserID { get; set; }
    public OrganizationStatus Status { get; set; }
    public string OrganizationName { get; set; }
    public string Address { get; set; }
    public string Email { get; set; }
    public string PhoneNumber { get; set; }
    public string TaxCode { get; set; }
    public DateTime CreatedDate { get; set; }
    public string CreatedBy { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime LastUpdatedDate { get; set; }
    public string LastUpdatedBy { get; set; }
    public ICollection<CompanyResponse> Companies { get; set; }
}
