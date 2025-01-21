using AutoMapper;
using BusinessLogicLayer.Models.Requests.SubscriptionRequest;
using Microsoft.Extensions.Logging;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.Subscription;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks.Interfaces;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services;

public class SubscriptionService : BaseService<Subscription, SubscriptionResponse, CreateOrUpdateSubscriptionRequest>, ISubscriptionService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ILogger<BaseService<Subscription, SubscriptionResponse, CreateOrUpdateSubscriptionRequest>> _logger;
    public SubscriptionService(IUnitOfWork unitOfWork, IMapper mapper, ILogger<BaseService<Subscription, SubscriptionResponse, CreateOrUpdateSubscriptionRequest>> logger) : base(unitOfWork, mapper, logger)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _logger = logger;
    }
}