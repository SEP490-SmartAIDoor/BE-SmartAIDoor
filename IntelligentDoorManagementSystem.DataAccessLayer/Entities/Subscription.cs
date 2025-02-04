using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

public class Subscription : BaseEntity
{
    public Guid CompanyTypeID { get; set; }
    public Guid? ParentSubscriptionId { get; set; }
    public string SubscriptionName { get; set; }
    public SubscriptionType SubscriptionType { get; set; }
    public PackageType PackageType { get; set; }
    public int Level { get; set; }
    public string Description { get; set; }
    public int FaceCount { get; set; }
    public int DeviceCount { get; set; }
    public double TotalPrice { get; set; }
    public int MinEmployees { get; set; }
    public int MaxEmployees { get; set; }
    public int DurationMonths { get; set; }
    
    public virtual CompanyType CompanyType { get; set; }
    public virtual Subscription ParentSubscription { get; set; }
    public virtual ICollection<Subscription> ChildSubscriptions { get; set; }
    public virtual ICollection<Order> Orders { get; set; }
}
