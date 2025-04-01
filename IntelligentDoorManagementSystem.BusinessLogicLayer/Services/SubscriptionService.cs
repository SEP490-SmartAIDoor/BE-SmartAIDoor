using AutoMapper;
using BusinessLogicLayer.Helpers;
using BusinessLogicLayer.Models.Requests.SubscriptionRequest;
using DataAccessLayer.RepositoryContracts;
using DataAccessLayer.RepositoryContracts.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.DTO;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.Subscription;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.RepositoryContracts.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks.Interfaces;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services;

public class SubscriptionService
    : BaseService<Subscription, SubscriptionResponse, CreateOrUpdateSubscriptionRequest>,
        ISubscriptionService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    private readonly ILogger<
        BaseService<Subscription, SubscriptionResponse, CreateOrUpdateSubscriptionRequest>
    > _logger;

    private readonly IUnitOfWork _unitOfWork;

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
                return BaseResponse<SubscriptionResponse>.ErrorResult(
                    $"Không tìm thấy id {request.CompanyTypeID} của loại công ty."
                );

            // Danh sách các subscription sẽ được thêm vào DB
            var subscriptionsToAdd = new List<Subscription>();
            Subscription responseSubscription = null;
            string successMessage = string.Empty;

            if (request.SubscriptionType == null)
            {
                // Tạo gói 1 tháng
                var mainSubscriptionMonthly = new Subscription
                {
                    Id = Guid.NewGuid(),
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

                // Tạo gói 12 tháng
                var mainSubscriptionYearly = new Subscription
                {
                    Id = Guid.NewGuid(),
                    CompanyTypeID = request.CompanyTypeID,
                    SubscriptionName = request.SubscriptionName,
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

                subscriptionsToAdd.Add(mainSubscriptionMonthly);
                subscriptionsToAdd.Add(mainSubscriptionYearly);

                // Lấy gói hàng tháng làm đối tượng trả về
                responseSubscription = mainSubscriptionMonthly;
                successMessage = "Gói Subscription đã tạo thành công! (Bao gồm 1 tháng và 12 tháng)";
            }
            else
            {
                // Tạo gói phụ nếu có SubscriptionType
                var subSubscriptionMonthly = new Subscription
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

                subscriptionsToAdd.Add(subSubscriptionMonthly);
                responseSubscription = subSubscriptionMonthly;
                successMessage = "Gói Subscription phụ đã tạo thành công!";
            }

            await _unitOfWork.GetRepository<ISubscriptionRepository>()
                .AddRangeAsync(subscriptionsToAdd);

            await _unitOfWork.SaveChangesAsync();

            var response = _mapper.Map<SubscriptionResponse>(responseSubscription);

            return BaseResponse<SubscriptionResponse>.SuccessResult(response, successMessage);
        }
        catch (UnauthorizedAccessException ex)
        {
            return BaseResponse<SubscriptionResponse>.ErrorResult(
                "Lỗi xác thực: " + ex.Message
            );
        }
        catch (Exception ex)
        {
            return BaseResponse<SubscriptionResponse>.ErrorResult(
                "Đã xuất hiện lỗi khi tạo gói!",
                new List<string> { ex.Message }
            );
        }
    }

    public async Task<BaseResponse<List<SubscriptionResponse>>> GetSubscriptionByPackageTypeAsync(
        PackageType packageType)
    {
        try
        {
            var subscriptions = await _unitOfWork
                .GetRepository<ISubscriptionRepository>()
                .GetQueryable()
                .Where(s => s.PackageType == packageType && !s.IsDeleted)
                .Include(s => s.CompanyType)
                .ToListAsync();

            if (!subscriptions.Any())
                return BaseResponse<List<SubscriptionResponse>>.ErrorResult(
                    $"Không tìm thấy gói nào với PackageType: {packageType}");

            var responses = _mapper.Map<List<SubscriptionResponse>>(subscriptions);
            return BaseResponse<List<SubscriptionResponse>>.SuccessResult(responses);
        }
        catch (Exception ex)
        {
            return BaseResponse<List<SubscriptionResponse>>.ErrorResult("Lỗi khi lấy danh sách Subscription.");
        }
    }

    public async Task<BaseResponse<List<SubscriptionResponse>>> GetParentSubscriptions()
    {
        try
        {
            var subscriptions = await _unitOfWork
                .GetRepository<ISubscriptionRepository>()
                .GetQueryable()
                .Where(s => s.ParentSubscription == null && !s.IsDeleted)
                .Include(s => s.CompanyType)
                .ToListAsync();

            if (!subscriptions.Any())
                return BaseResponse<List<SubscriptionResponse>>.ErrorResult(
                    $"Không tìm thấy gói nào!");

            var responses = _mapper.Map<List<SubscriptionResponse>>(subscriptions);
            return BaseResponse<List<SubscriptionResponse>>.SuccessResult(responses);
        }
        catch (Exception ex)
        {
            return BaseResponse<List<SubscriptionResponse>>.ErrorResult(ex.Message);
        }
    }

    public async Task<BaseResponse<List<SubscriptionResponse>>> GetSubscriptionsByParentSubscription(Guid Id)
    {
        try
        {
            var subscriptions = await _unitOfWork
                .GetRepository<ISubscriptionRepository>()
                .GetQueryable()
                .Where(s => s.ParentSubscriptionId == Id && !s.IsDeleted)
                .Include(s => s.ParentSubscription)
                .Include(s => s.ChildSubscriptions)
                .ToListAsync();

            if (!subscriptions.Any())
                return BaseResponse<List<SubscriptionResponse>>.ErrorResult(
                    $"Không tìm thấy gói nào!");

            var responses = _mapper.Map<List<SubscriptionResponse>>(subscriptions);
            return BaseResponse<List<SubscriptionResponse>>.SuccessResult(responses);
        }
        catch (Exception ex)
        {
            return BaseResponse<List<SubscriptionResponse>>.ErrorResult(ex.Message);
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
                    return BaseResponse<List<SubscriptionResponse>>.ErrorResult(
                        $"CompanyType with ID {request.CompanyTypeID} not found."
                    );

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
                return BaseResponse<SubscriptionResponse>.ErrorResult(
                    $"Subscription with ID {id} not found."
                );

            var companyType = await _unitOfWork
                .GetRepository<ICompanyTypeRepository>()
                .GetById(request.CompanyTypeID);
            if (companyType == null)
                return BaseResponse<SubscriptionResponse>.ErrorResult(
                    $"CompanyType with ID {request.CompanyTypeID} not found."
                );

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
                return BaseResponse<SubscriptionResponse>.ErrorResult(
                    $"Subscription with ID {id} not found"
                );

            var response = _mapper.Map<SubscriptionResponse>(subscription);
            return BaseResponse<SubscriptionResponse>.SuccessResult(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving subscription");
            return BaseResponse<SubscriptionResponse>.ErrorResult("Error retrieving subscription");
        }
    }

    public async Task<BaseResponse<SubscriptionResponse>> CreateEnterpriseSubscriptionAsync(SubscriptionCreateDto dto)
    {
        try
        {
            var currentUserId = UserHelper.GetCurrentUserId(_httpContextAccessor.HttpContext);
            var userPersonName = await GetUserPersonName(currentUserId);

            // Tìm Company theo CompanyName + OrganizationName
            var company = await _unitOfWork
                .GetRepository<ICompanyRepository>()
                .GetQueryable()
                .Include(c => c.Organization)
                .FirstOrDefaultAsync(c =>
                    c.CompanyName.ToLower().Trim() == dto.CompanyName.ToLower().Trim()
                    && c.Organization.OrganizationName.ToLower().Trim() == dto.OrganizationName.ToLower().Trim()
                    && !c.IsDeleted
                );

            if (company == null)
                return BaseResponse<SubscriptionResponse>.ErrorResult(
                    $"Không tìm thấy công ty '{dto.CompanyName}' thuộc tổ chức '{dto.OrganizationName}'"
                );


            var companyType = await _unitOfWork
                .GetRepository<ICompanyTypeRepository>()
                .GetById(company.CompanyTypeID);

            if (companyType == null)
                return BaseResponse<SubscriptionResponse>.ErrorResult(
                    $"Không tìm thấy loại công ty của {dto.CompanyName}"
                );

            // Tạo Subscription
            var subscription = new Subscription
            {
                Id = Guid.NewGuid(),
                CompanyTypeID = company.CompanyTypeID,
                SubscriptionName = dto.SubscriptionName,
                PackageType = PackageType.ENTERPRISE,
                MinEmployees = 0,
                MaxEmployees = dto.MaxEmployees,
                Description = dto.Description,
                DeviceCount = dto.DeviceCount,
                BasePrice = dto.BasePrice,
                DurationMonths = dto.DurationMonths,
                CreatedDate = GetLocalTime(),
                IsDeleted = false,
                CreatedBy = userPersonName,
                LastUpdatedBy = userPersonName
            };

            await _unitOfWork.GetRepository<ISubscriptionRepository>()
                .AddAsync(subscription);

            await _unitOfWork.SaveChangesAsync();

            var response = _mapper.Map<SubscriptionResponse>(subscription);

            return BaseResponse<SubscriptionResponse>.SuccessResult(
                response,
                "Gói Subscription ENTERPRISE đã tạo thành công!"
            );
        }
        catch (UnauthorizedAccessException ex)
        {
            return BaseResponse<SubscriptionResponse>.ErrorResult(
                "Lỗi xác thực: " + ex.Message
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi tạo gói Subscription ENTERPRISE");
            return BaseResponse<SubscriptionResponse>.ErrorResult(
                "Đã xuất hiện lỗi khi tạo gói!",
                new List<string> { ex.Message }
            );
        }
    }

    private async Task<string> GetUserPersonName(string userId)
    {
        var user = await _unitOfWork
            .GetRepositoryByEntity<ApplicationUser>()
            .GetQueryable()
            .FirstOrDefaultAsync(u => u.Id.ToString() == userId);

        if (user == null) throw new UnauthorizedAccessException("User not found.");

        return user.PersonName;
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
}