using BusinessLogicLayer.Models.Requests.SubscriptionRequest;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.Subscription;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;

public interface ISubscriptionService
    : IBaseService<Subscription, SubscriptionResponse, CreateOrUpdateSubscriptionRequest> { }
