using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace BusinessLogicLayer.Models.Momo;

public class TransactionResponseModel
{
    public Guid Id { get; set; }
    public double Amount { get; set; }
    public Guid UserId { get; set; }
    public Guid OrderId { get; set; }
    public string OrderInfo { get; set; }
    public Guid PaymentId { get; set; }
    public PaymentTransactionStatus Status { get; set; }
}
