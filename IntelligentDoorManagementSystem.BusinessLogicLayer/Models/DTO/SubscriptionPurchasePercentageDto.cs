namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.DTO;

public class SubscriptionPurchasePercentageDto
{
    public Guid SubscriptionId { get; set; }
    public string SubscriptionName { get; set; }
    public int PurchaseCount { get; set; }
    public double PurchasePercentage { get; set; }
}