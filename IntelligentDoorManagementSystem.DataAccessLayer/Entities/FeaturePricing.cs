using System.ComponentModel.DataAnnotations;
using DataAccessLayer.Entities;
using DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities
{
    public class FeaturePricing : BaseEntity
    {
        public string FeatureName { get; set; } 
        public double Price { get; set; }
        public FeatureType FeatureType { get; set; }
        public virtual ICollection<SubscriptionFeature> SubscriptionFeatures { get; set; } = new List<SubscriptionFeature>();
        public virtual ICollection<OrderFeature> OrderFeatures { get; set; } = new List<OrderFeature>();
    }
}