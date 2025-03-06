using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

public class Invoice : BaseEntity
{
    public Guid OrderID { get; set; }
    public string InvoiceCode { get; set; }
    public string Description { get; set; }
    public DateTime InvoiceDate { get; set; }
    public string PaymentMethod { get; set; }
    public PaymentStatus PaymentStatus { get; set; }
    public OrderStatus OrderStatus { get; set; }
    public string OrderCode { get; set; }
    public int TotalMaxEmployees { get; set; }
    public int TotalDevices { get; set; }
    public double TotalPrice { get; set; }
    public virtual Order Order { get; set; }
}
