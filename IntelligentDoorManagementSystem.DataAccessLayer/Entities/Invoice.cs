namespace SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

public class Invoice : BaseEntity
{
    public Guid OrderID { get; set; }
    public Guid PaymentID { get; set; }
    public string InvoiceCode { get; set; }
    public string Description { get; set; }
    public DateTime InvoiceDate { get; set; }
    public virtual Order Order { get; set; }
    public virtual Payment Payment { get; set; }
}
