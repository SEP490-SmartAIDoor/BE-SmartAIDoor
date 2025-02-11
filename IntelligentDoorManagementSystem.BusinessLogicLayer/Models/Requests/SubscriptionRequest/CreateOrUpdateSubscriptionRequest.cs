using System.ComponentModel.DataAnnotations;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace BusinessLogicLayer.Models.Requests.SubscriptionRequest
{
    public class CreateOrUpdateSubscriptionRequest : BaseRequest
    {
        public Guid CompanyTypeID { get; set; }
        public Guid? ParentSubscriptionId { get; set; }
        public string SubscriptionName { get; set; }
        public SubscriptionType? SubscriptionType { get; set; }
        public PackageType PackageType { get; set; }
        public string Description { get; set; }
        public int DeviceCount { get; set; }
        public double BasePrice { get; set; }
        public int MinEmployees { get; set; }
        public int MaxEmployees { get; set; }
        public int DurationMonths { get; set; }
    }
}