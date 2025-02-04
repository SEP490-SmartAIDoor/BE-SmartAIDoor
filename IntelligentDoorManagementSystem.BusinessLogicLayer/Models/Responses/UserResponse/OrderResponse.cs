namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.UserResponse;

public class OrderResponse
{
    public Guid Id { get; set; }
    public Guid OrderDetailID { get; set; }
    public DateTime OrderDate { get; set; }
    public double TotalPrice { get; set; }
    public int TotalEmployees { get; set; }
    public int TotalDevices { get; set; }
    public double BasePrice { get; set; }
    public string OrderType { get; set; }
    public string OrderStatus { get; set; }
    public int AddonQuantity { get; set; }
    public SubscriptionResponse Subscription { get; set; }
}