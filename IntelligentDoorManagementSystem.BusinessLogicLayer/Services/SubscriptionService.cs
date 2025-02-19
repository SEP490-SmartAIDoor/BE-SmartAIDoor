using AutoMapper;
using BusinessLogicLayer.Helpers;
using BusinessLogicLayer.Models.Requests.SubscriptionRequest;
using DataAccessLayer.RepositoryContracts.Interfaces;
using Microsoft.AspNetCore.Http;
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
    private readonly IHttpContextAccessor _httpContextAccessor;

    private readonly ILogger<
        BaseService<Subscription, SubscriptionResponse, CreateOrUpdateSubscriptionRequest>
    > _logger;

    public SubscriptionService(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ILogger<
            BaseService<Subscription, SubscriptionResponse, CreateOrUpdateSubscriptionRequest>
        > logger,
        IHttpContextAccessor httpContextAccessor,
        IDistributedCache cache
    )
        : base(unitOfWork, mapper, logger, cache)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
        _httpContextAccessor = httpContextAccessor;
    }

    private async Task<string> GetUserPersonName(string userId)
    {
        var user = await _unitOfWork
            .GetRepositoryByEntity<ApplicationUser>()
            .GetQueryable()
            .FirstOrDefaultAsync(u => u.Id.ToString() == userId);

        if (user == null)
        {
            throw new UnauthorizedAccessException("User not found.");
        }

        return user.PersonName;
    }

    public override async Task<BaseResponse<SubscriptionResponse>> CreateAsync(
        CreateOrUpdateSubscriptionRequest request)
    {
        try
        {
            var currentUserId = UserHelper.GetCurrentUserId(_httpContextAccessor.HttpContext);
            var userPersonName = await GetUserPersonName(currentUserId);

            var companyType = await _unitOfWork
                .GetRepository<ICompanyTypeRepository>()
                .GetById(request.CompanyTypeID);
            if (companyType == null)
            {
                return BaseResponse<SubscriptionResponse>.ErrorResult(
                    $"CompanyType with ID {request.CompanyTypeID} not found."
                );
            }

            SubscriptionResponse response; // Dùng một biến duy nhất

            if (request.SubscriptionType == null)
            {
                // Gói cha (PackageType nhưng không có SubscriptionType)
                var parentSubscription = new Subscription
                {
                    Id = Guid.NewGuid(),
                    CompanyTypeID = request.CompanyTypeID,
                    SubscriptionName = request.SubscriptionName,
                    PackageType = request.PackageType,
                    MinEmployees = request.MinEmployees,
                    MaxEmployees = request.MaxEmployees,
                    SubscriptionType = null,
                    Description = request.Description,
                    DeviceCount = request.DeviceCount,
                    BasePrice = request.BasePrice,
                    DurationMonths = 1,
                    CreatedDate = GetLocalTime(),
                    IsDeleted = false,
                    CreatedBy = userPersonName,
                    LastUpdatedBy = userPersonName
                };

                await _unitOfWork.GetRepository<ISubscriptionRepository>().AddAsync(parentSubscription);
                await _unitOfWork.SaveChangesAsync();

                response = _mapper.Map<SubscriptionResponse>(parentSubscription);
                return BaseResponse<SubscriptionResponse>.SuccessResult(response,
                    "Parent Subscription created successfully");
            }
            else
            {
                // Gói con (Có SubscriptionType)
                var subscriptionMonthly = new Subscription
                {
                    Id = Guid.NewGuid(),
                    ParentSubscriptionId = request.ParentSubscriptionId,
                    CompanyTypeID = request.CompanyTypeID,
                    SubscriptionName = request.SubscriptionName,
                    PackageType = request.PackageType,
                    MinEmployees = request.MinEmployees,
                    MaxEmployees = request.MaxEmployees,
                    SubscriptionType = request.SubscriptionType,
                    Description = request.Description,
                    DeviceCount = request.DeviceCount,
                    BasePrice = request.BasePrice,
                    DurationMonths = 1,
                    CreatedDate = GetLocalTime(),
                    IsDeleted = false,
                    CreatedBy = userPersonName,
                    LastUpdatedBy = userPersonName
                };

                var subscriptionYearly = new Subscription
                {
                    Id = Guid.NewGuid(),
                    ParentSubscriptionId = request.ParentSubscriptionId,
                    CompanyTypeID = request.CompanyTypeID,
                    SubscriptionName = request.SubscriptionName + " (Yearly)",
                    PackageType = request.PackageType,
                    MinEmployees = request.MinEmployees,
                    MaxEmployees = request.MaxEmployees,
                    SubscriptionType = request.SubscriptionType,
                    Description = request.Description,
                    DeviceCount = request.DeviceCount,
                    BasePrice = request.BasePrice * 12,
                    DurationMonths = 12,
                    CreatedDate = GetLocalTime(),
                    IsDeleted = false,
                    CreatedBy = userPersonName,
                    LastUpdatedBy = userPersonName
                };

                await _unitOfWork.GetRepository<ISubscriptionRepository>()
                    .AddRangeAsync(new[] { subscriptionMonthly, subscriptionYearly });

                await _unitOfWork.SaveChangesAsync();

                response = _mapper.Map<SubscriptionResponse>(subscriptionMonthly);
                return BaseResponse<SubscriptionResponse>.SuccessResult(response,
                    "Child Subscriptions created successfully");
            }
        }
        catch (UnauthorizedAccessException ex)
        {
            _logger.LogError(ex, "Authorization error creating subscription");
            return BaseResponse<SubscriptionResponse>.ErrorResult(ex.Message);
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


    public override async Task<BaseResponse<List<SubscriptionResponse>>> CreateRangeAsync(
        List<CreateOrUpdateSubscriptionRequest> requests
    )
    {
        try
        {
            var currentUserId = UserHelper.GetCurrentUserId(_httpContextAccessor.HttpContext);
            var userPersonName = await GetUserPersonName(currentUserId);

            var subscriptions = new List<Subscription>();
            foreach (var request in requests)
            {
                var companyType = await _unitOfWork
                    .GetRepository<ICompanyTypeRepository>()
                    .GetById(request.CompanyTypeID);
                if (companyType == null)
                {
                    return BaseResponse<List<SubscriptionResponse>>.ErrorResult(
                        $"CompanyType with ID {request.CompanyTypeID} not found."
                    );
                }

                var subscription = _mapper.Map<Subscription>(request);
                subscription.CompanyType = companyType;
                subscription.CompanyTypeID = companyType.Id;
                subscription.Code = GenerateCode(typeof(Subscription).Name.ToUpper());
                subscription.CreatedDate = GetLocalTime();
                subscription.IsDeleted = false;
                subscription.CreatedBy = userPersonName;
                subscription.LastUpdatedBy = userPersonName;

                subscriptions.Add(subscription);
            }

            await _unitOfWork.GetRepository<ISubscriptionRepository>().AddRangeAsync(subscriptions);
            await _unitOfWork.SaveChangesAsync();

            var responses = _mapper.Map<List<SubscriptionResponse>>(subscriptions);
            return BaseResponse<List<SubscriptionResponse>>.SuccessResult(
                responses,
                "Subscriptions created successfully"
            );
        }
        catch (UnauthorizedAccessException ex)
        {
            _logger.LogError(ex, "Authorization error creating subscriptions");
            return BaseResponse<List<SubscriptionResponse>>.ErrorResult(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating subscriptions");
            return BaseResponse<List<SubscriptionResponse>>.ErrorResult(
                "An error occurred while creating the subscriptions",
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
            var currentUserId = UserHelper.GetCurrentUserId(_httpContextAccessor.HttpContext);
            var userPersonName = await GetUserPersonName(currentUserId);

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

            existingSubscription.LastUpdatedBy = userPersonName;
            MappingToSubscription(request, existingSubscription, companyType);

            await _unitOfWork.SaveChangesAsync();

            var response = _mapper.Map<SubscriptionResponse>(existingSubscription);
            return BaseResponse<SubscriptionResponse>.SuccessResult(
                response,
                "Subscription updated successfully"
            );
        }
        catch (UnauthorizedAccessException ex)
        {
            _logger.LogError(ex, "Authorization error updating subscription");
            return BaseResponse<SubscriptionResponse>.ErrorResult(ex.Message);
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
        existingSubscription.BasePrice = request.BasePrice;
        existingSubscription.CompanyTypeID = request.CompanyTypeID;
        existingSubscription.DeviceCount = request.DeviceCount;
        existingSubscription.MinEmployees = request.MinEmployees;
        existingSubscription.MaxEmployees = request.MaxEmployees;
        //  existingSubscription.FaceCount = request.FaceCount;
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