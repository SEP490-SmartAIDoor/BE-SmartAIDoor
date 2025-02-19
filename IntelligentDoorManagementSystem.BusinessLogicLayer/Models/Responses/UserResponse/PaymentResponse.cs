using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.UserResponse;

public class PaymentResponse
{
    public Guid Id { get; set; }
    public double Amount { get; set; }
    public Guid UserId { get; set; }
    public Guid OrderId { get; set; }
    public string PersonName { get; set; }
    public PaymentStatus Status { get; set; }
    public PaymentMethod Method { get; set; }
}