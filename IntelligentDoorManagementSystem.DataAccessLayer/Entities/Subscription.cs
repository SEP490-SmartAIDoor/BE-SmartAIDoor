using DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

public class Subscription : BaseEntity
{
    public Guid CompanyTypeID { get; set; } // id companytype
    public string SubscriptionName { get; set; } // tên
    public PackageType PackageType { get; set; } // Gói cha
    public SubscriptionType? SubscriptionType { get; set; } // Gói con
    public int MaxEmployees { get; set; }
    public string Description { get; set; }
    public int DeviceCount { get; set; }
    public double BasePrice { get; set; }
    public int DurationMonths { get; set; }
    public virtual CompanyType CompanyType { get; set; }
    public virtual ICollection<OrderSubscription> OrderSubscriptions { get; set; }
    
    public virtual ICollection<SubscriptionFeature> SubscriptionFeatures { get; set; } =
        new List<SubscriptionFeature>();
}