using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

public class Transaction : BaseEntity
{
    public double Amount { get; set; }
    public Guid UserID { get; set; }
    public Guid PaymentId { get; set; }
    public Guid OrderId { get; set; }
    public string OrderInfo { get; set; }
    public Payment Payment { get; set; }
    public Order Order { get; set; }
    public PaymentTransactionStatus Status { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public string? TransactionId { get; set; } //vnpay
    public virtual ApplicationUser ApplicationUser { get; set; }
}