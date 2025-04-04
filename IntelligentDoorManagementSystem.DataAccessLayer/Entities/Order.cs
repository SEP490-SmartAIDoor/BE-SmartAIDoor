using System.Runtime.InteropServices.JavaScript;
using DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

public class Order : BaseEntity
{
    public Guid UserID { get; set; }

    public double TotalPrice { get; set; }
    public int TotalMaxEmployees { get; set; }
    public int TotalDevices { get; set; }
    public OrderType OrderType { get; set; }

    public OrderStatus OrderStatus { get; set; }

    public Guid CompanyId { get; set; }
    public virtual ICollection<OrderSubscription> OrderSubscriptions { get; set; }
    public virtual Payment Payment { get; set; }
    public virtual ApplicationUser ApplicationUser { get; set; }
    public virtual ICollection<Invoice> Invoices { get; set; } = new List<Invoice>();
    public virtual Company Company { get; set; }
    public virtual ICollection<OrderFeature> OrderFeatures { get; set; } = new List<OrderFeature>();
}