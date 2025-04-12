using DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
public class Organization : BaseEntity
{
    public Guid UserID { get; set; }
    public OrganizationStatus Status { get; set; }
    public string OrganizationName { get; set; }
    public string Address { get; set; }
    public string Email { get; set; }
    public string PhoneNumber { get; set; }
    public string? TaxCode { get; set; }
    public virtual ApplicationUser ApplicationUser { get; set; }
    public virtual ICollection<Company> Companies { get; set; }
    public virtual ICollection<OrganizationMember> Members { get; set; }
}
