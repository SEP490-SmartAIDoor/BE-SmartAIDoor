using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace BusinessLogicLayer.Models.Responses.OrderResponse;

public class OrderResponseModel
{
    public Guid Id { get; set; }
    public Guid UserID { get; set; }
    public List<Guid> SubscriptionIDs { get; set; }
    public double TotalPrice { get; set; }
    public OrderStatus  OrderStatus { get; set; }
    public string Code { get; set; }
}