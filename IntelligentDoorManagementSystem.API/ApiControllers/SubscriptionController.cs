using BusinessLogicLayer.Models.Requests.SubscriptionRequest;
using Microsoft.AspNetCore.Mvc;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.Subscription;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace IntelligentDoorManagementSystem.API.ApiControllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class
        SubscriptionController : BaseController<Subscription, SubscriptionResponse, CreateOrUpdateSubscriptionRequest>
    {
        private readonly ISubscriptionService _service;

        public SubscriptionController(ISubscriptionService service,
            ILogger<BaseController<Subscription, SubscriptionResponse, CreateOrUpdateSubscriptionRequest>> logger) :
            base(service, logger)
        {
        }
    }
}