using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

public class CompanyType : BaseEntity
{
    public TypeName TypeName { get; set; }
    
    public virtual ICollection<Subscription> Subscriptions { get; set; }
    public virtual ICollection<Company> Companies { get; set; }
}