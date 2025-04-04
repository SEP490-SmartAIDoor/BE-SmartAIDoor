using DataAccessLayer.Enums;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace DataAccessLayer.Entities;

public class SubscriptionFeature : BaseEntity
{
    public Guid SubscriptionId { get; set; }
    public Guid FeaturePricingId { get; set; }
        
    public virtual Subscription Subscription { get; set; }
    public virtual FeaturePricing FeaturePricing { get; set; }
}