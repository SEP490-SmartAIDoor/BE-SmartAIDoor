using System.ComponentModel.DataAnnotations;

namespace BusinessLogicLayer.Models.Requests.PaymentRequest

{
    public class PaymentRequestModel
    {
        [Required]
        public Guid UserId { get; set; }

        [Required]
        public Guid OrderId { get; set; }

        [Required]
        [Range(0.01, double.MaxValue, ErrorMessage = "Amount must be greater than 0")]
        public double Amount { get; set; }

        [Required]
        public string OrderInfo { get; set; }
    }
}