namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.DTO
{
    public class OrderDto
    {
        public string OrderId { get; set; }
        public DateTime CreatedDate { get; set; }
        public double TotalPrice { get; set; }
        public string OrderStatus { get; set; }
        public string CompanyName { get; set; }
    }
}