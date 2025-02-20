using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

public class Subscription : BaseEntity
{
    public Guid CompanyTypeID { get; set; } // id companytype
    public Guid? ParentSubscriptionId { get; set; } // id gói con
    public string SubscriptionName { get; set; } // tên
    public PackageType PackageType { get; set; } // Gói cha
    public SubscriptionType? SubscriptionType { get; set; } // Gói con
    public int MinEmployees { get; set; }
    public int MaxEmployees { get; set; }

    public string Description { get; set; }

    //  public int FaceCount { get; set; }  
    public int? DeviceCount { get; set; }
    public double? BasePrice { get; set; }
    public int? DurationMonths { get; set; }
    public virtual CompanyType CompanyType { get; set; }
    public virtual Subscription ParentSubscription { get; set; }
    public virtual ICollection<OrderSubscription> OrderSubscriptions { get; set; }
    public virtual ICollection<Subscription> ChildSubscriptions { get; set; }
}