using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;
using System.Collections.Generic;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.UserResponse;
using SubscriptionResponse = SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.Subscription.SubscriptionResponse;

namespace BusinessLogicLayer.Models.Responses.OrderResponse;

public class OrderResponse
{
    public Guid Id { get; set; }
    public Guid UserID { get; set; }
    public double TotalPrice { get; set; }
    public OrderStatus OrderStatus { get; set; }
    public string Code { get; set; }
    public Guid CompanyId { get; set; }
    public string CompanyName { get; set; }
    public Guid OrganizationId { get; set; }
    public string OrganizationName { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public List<Guid> SubscriptionIDs { get; set; } = new List<Guid>();
    public List<SubscriptionResponse> Subscriptions { get; set; } = new List<SubscriptionResponse>();
    public int TotalMinEmployees { get; set; } = 0;
    public int TotalMaxEmployees { get; set; } = 0;
    public int TotalDevices { get; set; } = 0;
    public PaymentResponse Payment { get; set; }
}