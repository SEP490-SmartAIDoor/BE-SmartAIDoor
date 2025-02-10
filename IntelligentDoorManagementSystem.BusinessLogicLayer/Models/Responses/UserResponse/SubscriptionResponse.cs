using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.UserResponse;

public class SubscriptionResponse
{
    public string SubscriptionName { get; set; }
    public SubscriptionType SubscriptionType { get; set; }
    public PackageType PackageType { get; set; }
    public int Level { get; set; }
    public string Description { get; set; }
}