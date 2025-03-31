using BusinessLogicLayer.Models.Requests.SubscriptionRequest;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.DTO;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.Subscription;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;

public interface ISubscriptionService
    : IBaseService<Subscription, SubscriptionResponse, CreateOrUpdateSubscriptionRequest>
{
    Task<BaseResponse<List<SubscriptionResponse>>> GetSubscriptionByPackageTypeAsync(PackageType packageType);
    Task<BaseResponse<List<SubscriptionResponse>>> GetSubscriptionsByParentSubscription(Guid Id);
    Task<BaseResponse<List<SubscriptionResponse>>> GetParentSubscriptions();
    Task<BaseResponse<SubscriptionResponse>> CreateEnterpriseSubscriptionAsync(SubscriptionCreateDto dto);

}