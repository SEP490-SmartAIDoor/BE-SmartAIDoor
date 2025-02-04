using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

public class Order : BaseEntity
{
    public Guid UserID { get; set; }
    public Guid SubscriptionID { get; set; }
    public DateTime OrderDate { get; set; }
    public double TotalPrice { get; set; }
    public int TotalEmployees { get; set; }
    public int TotalDevices { get; set; }
    public double BasePrice { get; set; }
    public OrderType OrderType { get; set; }
    public OrderStatus OrderStatus { get; set; }
    public int AddonQuantity { get; set; }
    
    public virtual Subscription Subscription { get; set; }
    public virtual Payment Payment { get; set; }
    public virtual ApplicationUser ApplicationUser { get; set; }
    public virtual ICollection<Invoice> Invoices { get; set; }
}
