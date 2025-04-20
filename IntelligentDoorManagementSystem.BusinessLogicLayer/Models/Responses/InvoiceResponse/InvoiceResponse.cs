using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.Subscription;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.InvoiceResponse
{
    public class InvoiceResponse
    {
        public Guid OrderId { get; set; }
        public Guid PaymentId { get; set; }
        public string InvoiceCode { get; set; }
        public DateTime InvoiceDate { get; set; }
        public string PaymentMethod { get; set; }
        public PaymentStatus PaymentStatus { get; set; }
        public string OrderCode { get; set; }
        public OrderStatus OrderStatus { get; set; }
        public string Description { get; set; }
        public int TotalMaxEmployees { get; set; }
        public int TotalDevices { get; set; }
        public double TotalPrice { get; set; }
        public List<SubscriptionResponse> Subscriptions { get; set; } = new();
        public string CompanyName { get; set; }
        public string OrganizationName { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public double MonthlyPrice { get; set; }
        public bool IsYearlyPrice { get; set; }
    }
}