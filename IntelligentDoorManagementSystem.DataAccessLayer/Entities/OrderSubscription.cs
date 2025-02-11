namespace SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

public class OrderSubscription
{
    public Guid OrderId { get; set; }
    public Order Order { get; set; }

    public Guid SubscriptionId { get; set; }
    public Subscription Subscription { get; set; }
}