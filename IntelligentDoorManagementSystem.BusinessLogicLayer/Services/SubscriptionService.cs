using AutoMapper;
using BusinessLogicLayer.Models.Requests.SubscriptionRequest;
using DataAccessLayer.Repositories.CompanyTypeRepo;
using DataAccessLayer.Repositories.SubscriptionRepo;
using DataAccessLayer.RepositoryContracts.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.Subscription;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.RepositoryContracts.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks.Interfaces;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services;

public class SubscriptionService
    : BaseService<Subscription, SubscriptionResponse, CreateOrUpdateSubscriptionRequest>,
        ISubscriptionService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<
        BaseService<Subscription, SubscriptionResponse, CreateOrUpdateSubscriptionRequest>
    > _logger;

    public SubscriptionService(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ILogger<BaseService<Subscription, SubscriptionResponse, CreateOrUpdateSubscriptionRequest>> logger,
        IDistributedCache cache
    )
        : base(unitOfWork, mapper, logger, cache)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public override async Task<BaseResponse<SubscriptionResponse>> CreateAsync(
        CreateOrUpdateSubscriptionRequest request
    )
    {
        try
        {
            var companyType = await _unitOfWork
                .GetRepository<ICompanyTypeRepository>()
                .GetById(request.CompanyTypeID);
            if (companyType == null)
            {
                return BaseResponse<SubscriptionResponse>.ErrorResult(
                    $"CompanyType with ID {request.CompanyTypeID} not found."
                );
            }

            var subscription = _mapper.Map<Subscription>(request);
            subscription.CompanyType = companyType;
            subscription.CompanyTypeID = companyType.Id;
            subscription.Code = GenerateCode(typeof(Subscription).Name.ToUpper());
            subscription.CreatedDate = GetLocalTime();
            subscription.IsDeleted = false;

            await _unitOfWork.GetRepository<ISubscriptionRepository>().AddAsync(subscription);
            await _unitOfWork.SaveChangesAsync();

            var response = _mapper.Map<SubscriptionResponse>(subscription);
            return BaseResponse<SubscriptionResponse>.SuccessResult(
                response,
                "Subscription created successfully"
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating subscription");
            return BaseResponse<SubscriptionResponse>.ErrorResult(
                "An error occurred while creating the subscription",
                new List<string> { ex.Message }
            );
        }
    }

    public override async Task<BaseResponse<SubscriptionResponse>> UpdateAsync(
        Guid id,
        CreateOrUpdateSubscriptionRequest request
    )
    {
        try
        {
            var existingSubscription = await _unitOfWork
                .GetRepository<ISubscriptionRepository>()
                .GetQueryable()
                .Include(s => s.CompanyType)
                .FirstOrDefaultAsync(s => s.Id == id && !s.IsDeleted);

            if (existingSubscription == null)
            {
                return BaseResponse<SubscriptionResponse>.ErrorResult(
                    $"Subscription with ID {id} not found."
                );
            }

            var companyType = await _unitOfWork
                .GetRepository<ICompanyTypeRepository>()
                .GetById(request.CompanyTypeID);
            if (companyType == null)
            {
                return BaseResponse<SubscriptionResponse>.ErrorResult(
                    $"CompanyType with ID {request.CompanyTypeID} not found."
                );
            }

            MappingToSubscription(request, existingSubscription, companyType);

            await _unitOfWork.SaveChangesAsync();

            var response = _mapper.Map<SubscriptionResponse>(existingSubscription);
            return BaseResponse<SubscriptionResponse>.SuccessResult(
                response,
                "Subscription updated successfully"
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating subscription");
            return BaseResponse<SubscriptionResponse>.ErrorResult(
                "An error occurred while updating the subscription",
                new List<string> { ex.Message }
            );
        }
    }

    private void MappingToSubscription(
        CreateOrUpdateSubscriptionRequest request,
        Subscription? existingSubscription,
        CompanyType companyType
    )
    {
        existingSubscription.SubscriptionName = request.SubscriptionName;
        existingSubscription.Description = request.Description;
        existingSubscription.TotalPrice = request.TotalPrice;
        existingSubscription.DurationMonths = request.DurationMonths;
        existingSubscription.CompanyTypeID = request.CompanyTypeID;
        existingSubscription.DeviceCount = request.DeviceCount;
        existingSubscription.MinEmployees = request.MinEmployees;
        existingSubscription.MaxEmployees = request.MaxEmployees;
        existingSubscription.FaceCount = request.FaceCount;
        existingSubscription.Level = request.Level;
        existingSubscription.PackageType = request.PackageType;
        existingSubscription.CompanyType = companyType;
        existingSubscription.LastUpdatedDate = GetLocalTime();
    }

    public override async Task<BaseResponse<List<SubscriptionResponse>>> GetAllAsync(
        CancellationToken cancellationToken = default
    )
    {
        try
        {
            var subscriptions = await _unitOfWork
                .GetRepository<ISubscriptionRepository>()
                .GetQueryable(cancellationToken)
                .Include(s => s.CompanyType)
                .Where(s => !s.IsDeleted)
                .ToListAsync(cancellationToken);

            var responses = _mapper.Map<List<SubscriptionResponse>>(subscriptions);
            return BaseResponse<List<SubscriptionResponse>>.SuccessResult(responses);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving subscriptions");
            return BaseResponse<List<SubscriptionResponse>>.ErrorResult(
                "Error retrieving subscriptions"
            );
        }
    }

    public override async Task<BaseResponse<SubscriptionResponse>> GetByIdAsync(Guid id)
    {
        try
        {
            var subscription = await _unitOfWork
                .GetRepository<ISubscriptionRepository>()
                .GetQueryable()
                .Include(s => s.CompanyType)
                .FirstOrDefaultAsync(s => s.Id == id && !s.IsDeleted);

            if (subscription == null)
            {
                return BaseResponse<SubscriptionResponse>.ErrorResult(
                    $"Subscription with ID {id} not found"
                );
            }

            var response = _mapper.Map<SubscriptionResponse>(subscription);
            return BaseResponse<SubscriptionResponse>.SuccessResult(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving subscription");
            return BaseResponse<SubscriptionResponse>.ErrorResult("Error retrieving subscription");
        }
    }
}