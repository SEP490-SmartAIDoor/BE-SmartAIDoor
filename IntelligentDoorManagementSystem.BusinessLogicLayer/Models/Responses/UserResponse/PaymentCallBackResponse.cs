using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.UserResponse
{
    public class PaymentCallBackResponse
    {
        public Guid PaymentId { get; set; }
        public Guid OrderId { get; set; }
        public double Amount { get; set; }
        public PaymentStatus PaymentStatus { get; set; }
        public PaymentMethod PaymentMethod { get; set; }
        public string OrderInfo { get; set; }
        public Guid? CompanyId { get; set; }
        public string CompanyName { get; set; }
        public Guid? OrganizationId { get; set; }
        public string OrganizationName { get; set; }
        public DateTime PaymentDate { get; set; }
        public string Message { get; set; }
    }
}