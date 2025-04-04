using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace DataAccessLayer.Entities;

public class OrderFeature : BaseEntity
{
    public Guid OrderId { get; set; }
    public Guid FeaturePricingId { get; set; }
    
    public virtual Order Order { get; set; }
    public virtual FeaturePricing FeaturePricing { get; set; }
}