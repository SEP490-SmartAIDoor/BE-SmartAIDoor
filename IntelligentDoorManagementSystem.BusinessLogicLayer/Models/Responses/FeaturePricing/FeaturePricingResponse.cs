using DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses;

public class FeaturePricingResponse
{
    public Guid Id { get; set; }
    public string FeatureName { get; set; }
    public double Price { get; set; }
    public FeatureType FeatureType { get; set; }
    public DateTime? CreatedDate { get; set; }
    public string? CreatedBy { get; set; }
    
    public DateTime? LastUpdatedDate { get; set; } 
}