using System.Runtime.InteropServices.JavaScript;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.UserResponse;

public class OrderResponse
{
    public Guid Id { get; set; }
    public Guid OrderDetailID { get; set; }
    public double TotalPrice { get; set; }
    public int TotalEmployees { get; set; }
    public int TotalDevices { get; set; }
    public double BasePrice { get; set; }
    public string OrderType { get; set; }
    public OrderStatus OrderStatus { get; set; }
    public int AddonQuantity { get; set; }
    public string Code { get; set; }
    public string CompanyName { get; set; }
    public string? OrganizationName { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public SubscriptionResponse Subscription { get; set; }
    public PaymentResponse Payment { get; set; }
    public double MonthlyPrice { get; set; }
}