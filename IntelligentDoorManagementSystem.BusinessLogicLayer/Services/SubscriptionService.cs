using AutoMapper;
using BusinessLogicLayer.Helpers;
using BusinessLogicLayer.Models.Requests.SubscriptionRequest;
using DataAccessLayer.Entities;
using DataAccessLayer.Enums;
using DataAccessLayer.Repositories;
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

    public async Task<BaseResponse<SubscriptionResponse>> CreateAsync(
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

            // Kiểm tra SubscriptionType có tồn tại không
            if (request.SubscriptionType == null)
            {
                return BaseResponse<SubscriptionResponse>.ErrorResult(
                    "Cần phải chỉ định SubscriptionType (DEVICE, EMPLOYEE hoặc BOTH) để tạo gói con."
                );
            }

            // Lấy các FeaturePricing phù hợp với SubscriptionType
            var featurePricings = new List<FeaturePricing>();

            if (request.SubscriptionType == SubscriptionType.BOTH)
            {
                // Đối với BOTH, lấy cả Device và Employee
                var deviceFeatures = await _unitOfWork
                    .GetRepositoryByEntity<FeaturePricing>()
                    .GetQueryable()
                    .Where(fp => fp.FeatureType == FeatureType.Device && !fp.IsDeleted)
                    .ToListAsync();

                var employeeFeatures = await _unitOfWork
                    .GetRepositoryByEntity<FeaturePricing>()
                    .GetQueryable()
                    .Where(fp => fp.FeatureType == FeatureType.Employee && !fp.IsDeleted)
                    .ToListAsync();

                featurePricings.AddRange(deviceFeatures);
                featurePricings.AddRange(employeeFeatures);
            }
            else
            {
                // Đối với các trường hợp khác, chuyển đổi SubscriptionType sang FeatureType
                var featureType = GetFeatureTypeFromSubscriptionType(request.SubscriptionType);
                featurePricings = await _unitOfWork
                    .GetRepositoryByEntity<FeaturePricing>()
                    .GetQueryable()
                    .Where(fp => fp.FeatureType == featureType && !fp.IsDeleted)
                    .ToListAsync();
            }

            if (!featurePricings.Any())
            {
                return BaseResponse<SubscriptionResponse>.ErrorResult(
                    "Không tìm thấy thông tin giá cho loại tính năng tương ứng với SubscriptionType"
                );
            }

            // Tạo Subscription ID
            var subscriptionId = Guid.NewGuid();

            // Tạo gói con với SubscriptionType
            var subSubscription = new Subscription
            {
                Id = subscriptionId,
                CompanyTypeID = request.CompanyTypeID,
                SubscriptionName = request.SubscriptionName,
                PackageType = request.PackageType,
                MaxEmployees = request.MaxEmployees,
                SubscriptionType = request.SubscriptionType,
                Description = request.Description,
                DeviceCount = request.DeviceCount,
                BasePrice = await CalculateBasePrice(request.SubscriptionType, request.PackageType, request.DeviceCount,
                    request.MaxEmployees),
                CreatedDate = GetLocalTime(),
                IsDeleted = false,
                CreatedBy = userPersonName,
                LastUpdatedBy = userPersonName
            };

            await _unitOfWork.GetRepository<ISubscriptionRepository>()
                .AddAsync(subSubscription);

            // Tạo các SubscriptionFeature tương ứng
            var subscriptionFeatures = new List<SubscriptionFeature>();

            foreach (var feature in featurePricings)
            {
                subscriptionFeatures.Add(new SubscriptionFeature
                {
                    Id = Guid.NewGuid(),
                    SubscriptionId = subscriptionId,
                    FeaturePricingId = feature.Id,
                    CreatedDate = GetLocalTime(),
                    IsDeleted = false,
                    CreatedBy = userPersonName,
                    LastUpdatedBy = userPersonName
                });
            }

            // Thêm các FeaturePricing phổ biến khác (nếu cần)
            var commonFeatures = await _unitOfWork
                .GetRepositoryByEntity<FeaturePricing>()
                .GetQueryable()
                .Where(fp => fp.FeatureType == FeatureType.Cloud && !fp.IsDeleted)
                .ToListAsync();

            foreach (var feature in commonFeatures)
            {
                // Kiểm tra xem feature đã tồn tại trong danh sách chưa
                if (!subscriptionFeatures.Any(sf => sf.FeaturePricingId == feature.Id))
                {
                    subscriptionFeatures.Add(new SubscriptionFeature
                    {
                        Id = Guid.NewGuid(),
                        SubscriptionId = subscriptionId,
                        FeaturePricingId = feature.Id,
                        CreatedDate = GetLocalTime(),
                        IsDeleted = false,
                        CreatedBy = userPersonName,
                        LastUpdatedBy = userPersonName
                    });
                }
            }

            await _unitOfWork.GetRepositoryByEntity<SubscriptionFeature>()
                .AddRangeAsync(subscriptionFeatures);

            await _unitOfWork.SaveChangesAsync();

            var response = _mapper.Map<SubscriptionResponse>(subSubscription);

            return BaseResponse<SubscriptionResponse>.SuccessResult(response,
                "Gói dịch vụ phụ đã tạo thành công!");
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

    // Phương thức phụ trợ để chuyển đổi từ SubscriptionType sang FeatureType tương ứng
    private FeatureType GetFeatureTypeFromSubscriptionType(SubscriptionType? subscriptionType)
    {
        switch (subscriptionType)
        {
            case SubscriptionType.DEVICE:
                return FeatureType.Device;
            case SubscriptionType.EMPLOYEE:
                return FeatureType.Employee;
            case SubscriptionType.BOTH:
                // Trong trường hợp BOTH, chúng ta sẽ lấy cả Device, Employee và Cloud feature
                // Nhưng ở đây chúng ta chỉ trả về một loại, và sẽ xử lý thêm trong phương thức chính
                return FeatureType.Device;
            default:
                return FeatureType.Device; // Mặc định
        }
    }

    private async Task<double> CalculateBasePrice(SubscriptionType? subscriptionType, PackageType packageType,
        int deviceCount, int maxEmployees)
    {
        try
        {
            // Lấy thông tin giá từ bảng FeaturePricing
            var deviceFeature = await _unitOfWork
                .GetRepository<IFeaturePricingRepository>()
                .GetQueryable()
                .FirstOrDefaultAsync(fp => fp.FeatureType == FeatureType.Device && !fp.IsDeleted);

            var employeeFeature = await _unitOfWork
                .GetRepository<IFeaturePricingRepository>()
                .GetQueryable()
                .FirstOrDefaultAsync(fp => fp.FeatureType == FeatureType.Employee && !fp.IsDeleted);

            var cloudFeature = await _unitOfWork
                .GetRepository<IFeaturePricingRepository>()
                .GetQueryable()
                .FirstOrDefaultAsync(fp => fp.FeatureType == FeatureType.Cloud && !fp.IsDeleted);

            if (deviceFeature == null || employeeFeature == null || cloudFeature == null)
            {
                _logger.LogError("Không tìm thấy thông tin giá từ bảng FeaturePricing");
                return 0;
            }

            double basePrice = 0;

            // Tính toán giá dựa trên SubscriptionType
            switch (subscriptionType)
            {
                case SubscriptionType.DEVICE:
                    // Chỉ tính phí thiết bị
                    basePrice = deviceCount * deviceFeature.Price;
                    break;

                case SubscriptionType.EMPLOYEE:
                    // Chỉ tính phí nhân viên
                    basePrice = maxEmployees * employeeFeature.Price;
                    break;

                case SubscriptionType.BOTH:
                    // Tính cả phí thiết bị và nhân viên
                    basePrice = (deviceCount * deviceFeature.Price) + (maxEmployees * employeeFeature.Price);
                    break;

                default:
                    return 0;
            }

            // Làm tròn xuống đến triệu
            return basePrice;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi tính toán giá từ FeaturePricing");
            return 0;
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
            return BaseResponse<List<SubscriptionResponse>>.ErrorResult("Lỗi khi lấy danh sách gói dịch vụ.");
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
            // Lấy danh sách subscriptions
            var subscriptions = await _unitOfWork
                .GetRepository<ISubscriptionRepository>()
                .GetQueryable(cancellationToken)
                .Include(s => s.CompanyType)
                .Where(s => !s.IsDeleted)
                .ToListAsync(cancellationToken);

            // Lấy giá của FeaturePricing với FeatureType.Device
            var deviceFeature = await _unitOfWork
                .GetRepository<IFeaturePricingRepository>()
                .GetQueryable()
                .FirstOrDefaultAsync(fp => fp.FeatureType == FeatureType.Device && !fp.IsDeleted, cancellationToken);

            if (deviceFeature == null)
            {
                _logger.LogError("Không tìm thấy FeaturePricing cho FeatureType.Device");
                return BaseResponse<List<SubscriptionResponse>>.ErrorResult(
                    "Không thể tính giá hàng tháng vì thiếu thông tin FeaturePricing cho thiết bị."
                );
            }

            // Map subscriptions sang SubscriptionResponse và tính MonthlyPrice
            var responses = subscriptions.Select(subscription =>
            {
                var response = _mapper.Map<SubscriptionResponse>(subscription);
                // Tính MonthlyPrice: BasePrice - (DeviceCount * DevicePrice)
                response.MonthlyPrice = subscription.BasePrice - (subscription.DeviceCount * deviceFeature.Price);
                return response;
            }).ToList();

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
            // Lấy subscription theo ID
            var subscription = await _unitOfWork
                .GetRepository<ISubscriptionRepository>()
                .GetQueryable()
                .Include(s => s.CompanyType)
                .FirstOrDefaultAsync(s => s.Id == id && !s.IsDeleted);

            if (subscription == null)
                return BaseResponse<SubscriptionResponse>.ErrorResult(
                    $"Subscription with ID {id} not found"
                );

            // Lấy giá của FeaturePricing với FeatureType.Device
            var deviceFeature = await _unitOfWork
                .GetRepository<IFeaturePricingRepository>()
                .GetQueryable()
                .FirstOrDefaultAsync(fp => fp.FeatureType == FeatureType.Device && !fp.IsDeleted);

            if (deviceFeature == null)
            {
                _logger.LogError("Không tìm thấy FeaturePricing cho FeatureType.Device");
                return BaseResponse<SubscriptionResponse>.ErrorResult(
                    "Không thể tính giá hàng tháng vì thiếu thông tin FeaturePricing cho thiết bị."
                );
            }

            // Map sang SubscriptionResponse và tính MonthlyPrice
            var response = _mapper.Map<SubscriptionResponse>(subscription);
            response.MonthlyPrice = subscription.BasePrice - (subscription.DeviceCount * deviceFeature.Price);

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

            // Lấy thông tin các FeaturePricing
            var featurePricings = await _unitOfWork
                .GetRepositoryByEntity<FeaturePricing>()
                .GetQueryable()
                .Where(fp => !fp.IsDeleted)
                .ToListAsync();

            if (!featurePricings.Any())
                return BaseResponse<SubscriptionResponse>.ErrorResult(
                    "Không tìm thấy thông tin giá tính năng trong hệ thống"
                );

            // Tạo Subscription với ID mới
            var subscriptionId = Guid.NewGuid();
            var subscription = new Subscription
            {
                Id = subscriptionId,
                CompanyTypeID = company.CompanyTypeID,
                SubscriptionName = dto.SubscriptionName,
                PackageType = PackageType.ENTERPRISE,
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

            // Tạo các SubscriptionFeature
            var subscriptionFeatures = new List<SubscriptionFeature>();

            foreach (var feature in featurePricings)
            {
                subscriptionFeatures.Add(new SubscriptionFeature
                {
                    Id = Guid.NewGuid(),
                    SubscriptionId = subscriptionId,
                    FeaturePricingId = feature.Id,
                    CreatedDate = GetLocalTime(),
                    IsDeleted = false,
                    CreatedBy = userPersonName,
                    LastUpdatedBy = userPersonName
                });
            }

            await _unitOfWork.GetRepositoryByEntity<SubscriptionFeature>()
                .AddRangeAsync(subscriptionFeatures);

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
        existingSubscription.MaxEmployees = request.MaxEmployees;
        //  existingSubscription.FaceCount = request.FaceCount;
        existingSubscription.PackageType = request.PackageType;
        existingSubscription.CompanyType = companyType;
        existingSubscription.LastUpdatedDate = GetLocalTime();
    }
}