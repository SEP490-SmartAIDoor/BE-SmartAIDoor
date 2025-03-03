using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.CompanyType;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.Subscription
{
    public class SubscriptionResponse
    {
        public Guid? Id { get; set; }
        public Guid? ParentSubscriptionId { get; set; }
        public string? Code { get; set; }
        public string SubscriptionName { get; set; }
        public SubscriptionType? SubscriptionType { get; set; }
        public PackageType PackageType { get; set; }
        public string Description { get; set; }
        public int DeviceCount { get; set; }
        public double BasePrice { get; set; }
        public int MinEmployees { get; set; }
        public int MaxEmployees { get; set; }
        public int DurationMonths { get; set; }
        public bool IsDeleted { get; set; }
        public Guid CompanyTypeID { get; set; }
        public CompanyTypeResponse CompanyType { get; set; }
        public DateTime CreatedDate { get; set; }
        public string CreatedBy { get; set; }
        public string LastUpdatedBy { get; set; }
    }
}