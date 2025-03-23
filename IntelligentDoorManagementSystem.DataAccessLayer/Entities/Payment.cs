using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

public class Payment : BaseEntity
{
    public double Amount { get; set; }
    public Guid UserId { get; set; }
    public Guid OrderId { get; set; }
    public string PersonName { get; set; }
    public PaymentStatus Status { get; set; }
    public PaymentMethod Method { get; set; }
    public string OrderInfo { get; set; } = string.Empty;
    public virtual Order Order { get; set; }
    public virtual ApplicationUser ApplicationUser { get; set; }
    public virtual ICollection<Invoice> Invoices { get; set; } = new List<Invoice>();
}