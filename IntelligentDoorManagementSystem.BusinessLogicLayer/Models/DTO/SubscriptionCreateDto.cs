using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.DTO
{
    public class SubscriptionCreateDto
    {
        public string CompanyName { get; set; }

        public string SubscriptionName { get; set; } // Tên gói

        public int MaxEmployees { get; set; }

        public string Description { get; set; }

        public int DeviceCount { get; set; }

        public double BasePrice { get; set; }

        public int DurationMonths { get; set; }
    }
}