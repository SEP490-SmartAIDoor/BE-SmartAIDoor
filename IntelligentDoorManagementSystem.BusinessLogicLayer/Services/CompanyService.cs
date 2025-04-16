using System.Linq.Expressions;
using System.Security.Claims;
using AutoMapper;
using BusinessLogicLayer.Helpers;
using BusinessLogicLayer.Models.Requests.CompanyRequest;
using BusinessLogicLayer.Models.Requests.LocationRequest;
using BusinessLogicLayer.Models.Responses.CompanyResponse;
using BusinessLogicLayer.ServiceContracts;
using DataAccessLayer.Entities;
using DataAccessLayer.Enums;
using DataAccessLayer.Repositories;
using DataAccessLayer.RepositoryContracts;
using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.RepositoryContracts.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks.Interfaces;

namespace BusinessLogicLayer.Services
{
    public class CompanyService : BaseService<Company, CompanyResponse, CreateOrUpdateCompanyRequest>, ICompanyService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<BaseService<Company, CompanyResponse, CreateOrUpdateCompanyRequest>> _logger;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IValidator<CreateOrUpdateCompanyRequest> _companyValidator;
        private readonly IValidator<CreateOrUpdateLocationRequest> _locationValidator;
        private readonly IBaseRepository<Organization> _organizationRepository;
        private readonly IBaseRepository<CompanyType> _companyTypeRepository;
        private readonly IBaseRepository<Location> _locationRepository;
        private readonly IBaseRepository<ApplicationUser> _userRepository;
        private readonly IBaseRepository<OrganizationMember> _organizationMemberRepository;

        public CompanyService(
            IUnitOfWork unitOfWork,
            IMapper mapper,
            ILogger<BaseService<Company, CompanyResponse, CreateOrUpdateCompanyRequest>> logger,
            IHttpContextAccessor httpContextAccessor,
            IValidator<CreateOrUpdateCompanyRequest> companyValidator,
            IValidator<CreateOrUpdateLocationRequest> locationValidator,
            IDistributedCache cache)
            : base(unitOfWork, mapper, logger, cache)
        {
            _unitOfWork = unitOfWork;
            _logger = logger;
            _httpContextAccessor = httpContextAccessor;
            _companyValidator = companyValidator;
            _locationValidator = locationValidator;
            _organizationRepository = _unitOfWork.GetRepositoryByEntity<Organization>();
            _companyTypeRepository = _unitOfWork.GetRepositoryByEntity<CompanyType>();
            _locationRepository = _unitOfWork.GetRepositoryByEntity<Location>();
            _userRepository = _unitOfWork.GetRepositoryByEntity<ApplicationUser>();
            _organizationMemberRepository = _unitOfWork.GetRepositoryByEntity<OrganizationMember>();
        }

        public override async Task<BaseResponse<List<CompanyResponse>>> GetAllAsync(
            CancellationToken cancellationToken = default)
        {
            try
            {
                await InvalidateCache(GetAllItemsCacheKey());
                var cacheKey = GetAllItemsCacheKey();
                var companies = await GetFromCacheOrDatabase<List<CompanyResponse>>(
                    cacheKey,
                    async () =>
                    {
                        var currentUserId = GetCurrentUserId();
                        var isAdmin = IsUserAdmin();

                        // Lấy danh sách các tổ chức mà người dùng là chủ sở hữu (Customer)
                        var ownedOrgIds = await _organizationRepository.GetQueryable()
                            .Where(o => o.UserID == currentUserId && !o.IsDeleted)
                            .Select(o => o.Id)
                            .ToListAsync(cancellationToken);

                        // Lấy danh sách các tổ chức mà người dùng là thành viên (Organization Members)
                        var memberOrgIds = await _organizationMemberRepository.GetQueryable()
                            .Where(m => m.UserId == currentUserId &&
                                        !m.IsDeleted &&
                                        m.IsActive &&
                                        (m.MemberRole == OrganizationMemberRole.CompanyManager ||
                                         m.MemberRole == OrganizationMemberRole.LocationManager))
                            .Select(m => m.OrganizationId)
                            .ToListAsync(cancellationToken);

                        // Kết hợp cả hai danh sách (loại bỏ trùng lặp)
                        var accessibleOrgIds = ownedOrgIds.Union(memberOrgIds).ToList();

                        // Lấy tất cả các công ty không bị xóa
                        var query = _repository.GetQueryable()
                            .AsSplitQuery()
                            .Include(c => c.Organization)
                            .Include(c => c.CompanyType)
                            .Include(c => c.Location)
                            .Where(c => !c.IsDeleted);

                        if (!isAdmin)
                        {
                            // Lấy các công ty thuộc tổ chức mà người dùng hoặc là chủ sở hữu hoặc là thành viên
                            query = query.Where(c => accessibleOrgIds.Contains(c.OrganizationID));
                        }

                        var companiesFromDb = await query
                            .OrderByDescending(c => c.CreatedDate)
                            .Select(c => _mapper.Map<CompanyResponse>(c))
                            .ToListAsync(cancellationToken);

                        return companiesFromDb;
                    });

                return BaseResponse<List<CompanyResponse>>.SuccessResult(companies);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving companies");
                return BaseResponse<List<CompanyResponse>>.ErrorResult("Error retrieving companies");
            }
        }

        public override async Task<BaseResponse<CompanyResponse>> GetByIdAsync(Guid id)
        {
            try
            {
                await InvalidateCache(GetAllItemsCacheKey());
                var cacheKey = GetItemCacheKey(id);
                var company = await GetFromCacheOrDatabase<CompanyResponse>(
                    cacheKey,
                    async () =>
                    {
                        var currentUserId = GetCurrentUserId();
                        var isAdmin = IsUserAdmin();

                        // Lấy thông tin về công ty và organizationId của nó
                        var companyInfo = await _repository.GetQueryable()
                            .Where(c => c.Id == id && !c.IsDeleted)
                            .Select(c => new { c.OrganizationID })
                            .FirstOrDefaultAsync();

                        if (companyInfo == null)
                            return null;

                        // Kiểm tra quyền truy cập nếu không phải admin
                        if (!isAdmin)
                        {
                            // Kiểm tra xem người dùng có phải là chủ sở hữu của tổ chức không
                            var isOwner = await _organizationRepository.GetQueryable()
                                .AnyAsync(o =>
                                    o.Id == companyInfo.OrganizationID && o.UserID == currentUserId && !o.IsDeleted);

                            if (!isOwner)
                            {
                                // Nếu không phải chủ sở hữu, kiểm tra xem có phải là thành viên không
                                var isMember = await _organizationMemberRepository.GetQueryable()
                                    .AnyAsync(m => m.OrganizationId == companyInfo.OrganizationID &&
                                                   m.UserId == currentUserId &&
                                                   !m.IsDeleted &&
                                                   m.IsActive &&
                                                   (m.MemberRole == OrganizationMemberRole.CompanyManager ||
                                                    m.MemberRole == OrganizationMemberRole.LocationManager));

                                if (!isMember)
                                    return null;
                            }
                        }

                        // Lấy thông tin chi tiết công ty
                        var query = _repository.GetQueryable()
                            .AsSplitQuery()
                            .AsNoTracking()
                            .Include(c => c.Organization)
                            .Include(c => c.CompanyType)
                            .Include(c => c.Location)
                            .Include(c => c.Orders)
                            .ThenInclude(c => c.OrderSubscriptions)
                            .ThenInclude(c => c.Subscription)
                            .Where(c => c.Id == id && !c.IsDeleted);

                        var companyFromDb = await query
                            .Select(c => _mapper.Map<CompanyResponse>(c))
                            .FirstOrDefaultAsync();

                        return companyFromDb;
                    });

                if (company == null)
                    return BaseResponse<CompanyResponse>.ErrorResult("Company not found or you don't have permission to view it");

                return BaseResponse<CompanyResponse>.SuccessResult(company);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetByIdAsync for Company with ID {Id}", id);
                return BaseResponse<CompanyResponse>.ErrorResult("Error retrieving company");
            }
        }

        public override async Task<BaseListResponse<CompanyResponse>> GetPagedListAsync(
            Expression<Func<Company, bool>> filter = null,
            string searchTerm = null,
            string orderBy = null,
            string includeProperties = null,
            int pageIndex = 1,
            int pageSize = 10,
            CancellationToken cancellationToken = default)
        {
            try
            {
                await InvalidatePagedCache();
                var cacheKey = GetPagedCacheKey(pageIndex, pageSize, filter?.ToString(), orderBy, searchTerm);

                var pagedResult = await GetFromCacheOrDatabase<BaseListResponse<CompanyResponse>>(
                    cacheKey,
                    async () =>
                    {
                        var currentUserId = GetCurrentUserId();
                        var isAdmin = IsUserAdmin();
 
                        // Lấy danh sách các tổ chức mà người dùng là chủ sở hữu (Customer)
                        var ownedOrgIds = await _organizationRepository.GetQueryable()
                            .Where(o => o.UserID == currentUserId && !o.IsDeleted)
                            .Select(o => o.Id)
                            .ToListAsync(cancellationToken);
 
                        // Lấy danh sách các tổ chức mà người dùng là thành viên (Organization Members)
                        var memberOrgIds = await _organizationMemberRepository.GetQueryable()
                            .Where(m => m.UserId == currentUserId &&
                                        !m.IsDeleted &&
                                        m.IsActive &&
                                        (m.MemberRole == OrganizationMemberRole.CompanyManager ||
                                         m.MemberRole == OrganizationMemberRole.LocationManager))
                            .Select(m => m.OrganizationId)
                            .ToListAsync(cancellationToken);
 
                        // Kết hợp cả hai danh sách (loại bỏ trùng lặp)
                        var accessibleOrgIds = ownedOrgIds.Union(memberOrgIds).ToList();
                        var query = BuildBaseQuery()
                            .AsNoTracking()
                            .Where(c => !c.IsDeleted);

                        if (!isAdmin)
                        {
                            // Lấy các công ty thuộc tổ chức mà người dùng hoặc là chủ sở hữu hoặc là thành viên
                            query = query.Where(c => accessibleOrgIds.Contains(c.OrganizationID));
                        }

                        // Apply search filter
                        if (!string.IsNullOrWhiteSpace(searchTerm))
                        {
                            query = ApplySearchFilter(query, searchTerm);
                        }

                        // Apply additional filter if provided
                        if (filter != null)
                        {
                            query = query.Where(filter);
                        }

                        var totalCount = await query.CountAsync(cancellationToken);

                        // Apply ordering
                        query = ApplySorting(query, orderBy);

                        // Apply pagination
                        var companies = await query
                            .Skip((pageIndex - 1) * pageSize)
                            .Take(pageSize)
                            .Select(c => _mapper.Map<CompanyResponse>(c))
                            .ToListAsync(cancellationToken);

                        return BaseListResponse<CompanyResponse>.SuccessResult(
                            data: companies,
                            totalCount: totalCount,
                            pageSize: pageSize,
                            currentPage: pageIndex
                        );
                    });

                return pagedResult;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetPagedListAsync for Company");
                return BaseListResponse<CompanyResponse>.ErrorResult("Error retrieving paged company list");
            }
        }

        public override async Task<BaseResponse<CompanyResponse>> CreateAsync(CreateOrUpdateCompanyRequest request)
        {
            try
            {
                if (request == null)
                    throw new ArgumentNullException(nameof(request));

                // Validate các trường bắt buộc
                if (string.IsNullOrWhiteSpace(request.CompanyName))
                    return BaseResponse<CompanyResponse>.ErrorResult("Tên công ty không được để trống.");

                if (request.OrganizationID == Guid.Empty)
                    return BaseResponse<CompanyResponse>.ErrorResult("Tổ chức không hợp lệ.");

                if (request.Location == null)
                    return BaseResponse<CompanyResponse>.ErrorResult("Địa chỉ công ty không được để trống.");

                // Lấy người dùng hiện tại
                var currentUserId = UserHelper.GetCurrentUserId(_httpContextAccessor.HttpContext);
                    
                // Kiểm tra quyền tạo công ty trong tổ chức
                var hasPermission = await HasPermissionForOrganization(request.OrganizationID, Guid.Parse(currentUserId), false);
                if (!hasPermission)
                {
                    return BaseResponse<CompanyResponse>.ErrorResult("Bạn không có quyền tạo công ty cho tổ chức này.");
                }
                
                var userPersonName = await GetUserPersonName(currentUserId);

                // Kiểm tra Organization
                var organization = await _organizationRepository.GetQueryable()
                    .FirstOrDefaultAsync(o => o.Id == request.OrganizationID && !o.IsDeleted);

                if (organization == null)
                    return BaseResponse<CompanyResponse>.ErrorResult("Tổ chức không tồn tại.");

                // Kiểm tra trùng tên công ty toàn hệ thống
                var existingCompany = await _unitOfWork
                    .GetRepositoryByEntity<Company>()
                    .GetQueryable()
                    .FirstOrDefaultAsync(c =>
                        c.CompanyName.ToLower().Trim() == request.CompanyName.ToLower().Trim()
                        && !c.IsDeleted
                    );

                if (existingCompany != null)
                {
                    return BaseResponse<CompanyResponse>.ErrorResult(
                        $"Tên công ty '{request.CompanyName}' đã tồn tại trong hệ thống."
                    );
                }

                // Xác định loại công ty theo số nhân viên
                var companyType = await GetCompanyTypeByEmployeeCount(request.EmployeeCount);
                if (companyType == null)
                    return BaseResponse<CompanyResponse>.ErrorResult("Loại công ty không hợp lệ.");

                // Mapping
                var company = _mapper.Map<Company>(request);
                company.Code = GenerateCode(typeof(Company).Name.ToUpper());
                company.CreatedBy = userPersonName;
                company.LastUpdatedBy = userPersonName;
                company.CreatedDate = GetLocalTime();
                company.LastUpdatedDate = GetLocalTime();
                company.IsDeleted = false;
                company.CompanyTypeID = companyType.Id;

                var location = _mapper.Map<Location>(request.Location);
                location.Code = GenerateCode(typeof(Location).Name.ToUpper());
                location.CompanyID = company.Id;
                location.CreatedBy = userPersonName;
                location.LastUpdatedBy = userPersonName;
                location.CreatedDate = GetLocalTime();
                location.LastUpdatedDate = GetLocalTime();
                location.IsDeleted = false;

                // Lưu transaction
                CompanyResponse response = null;
                await _unitOfWork.ExecuteInTransactionAsync(async () =>
                {
                    await _unitOfWork.GetRepositoryByEntity<Company>().AddAsync(company);
                    await _unitOfWork.SaveChangesAsync();

                    location.CompanyID = company.Id;
                    await _unitOfWork.GetRepositoryByEntity<Location>().AddAsync(location);
                    await _unitOfWork.SaveChangesAsync();

                    response = _mapper.Map<CompanyResponse>(company);
                });

                await InvalidateAllCompanyCache();
                return BaseResponse<CompanyResponse>.SuccessResult(response, "Tạo công ty thành công.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tạo công ty.");
                return BaseResponse<CompanyResponse>.ErrorResult("Lỗi hệ thống khi tạo công ty.");
            }
        }

        public override async Task<BaseResponse<CompanyResponse>> UpdateAsync(
            Guid id,
            CreateOrUpdateCompanyRequest request)
        {
            try
            {
                if (request == null)
                    throw new ArgumentNullException(nameof(request));

                var validationResult = await _companyValidator.ValidateAsync(request);
                if (!validationResult.IsValid)
                {
                    string errors = string.Join(", ", validationResult.Errors.Select(e => e.ErrorMessage));
                    return BaseResponse<CompanyResponse>.ErrorResult(errors);
                }

                var company = await _repository.GetQueryable()
                    .AsSplitQuery()
                    .AsNoTracking()
                    .Include(c => c.Organization)
                    .FirstOrDefaultAsync(c => c.Id == id && !c.IsDeleted);

                if (company == null)
                    return BaseResponse<CompanyResponse>.ErrorResult("Không tìm thấy công ty");

                var currentUserId = GetCurrentUserId();
                if (!await HasPermissionForCompany(company, currentUserId))
                {
                    return BaseResponse<CompanyResponse>.ErrorResult(
                        "Bạn không có quyền cập nhật công ty này");
                }
                
                // Kiểm tra trùng tên công ty toàn hệ thống
                var existingCompany = await _unitOfWork
                    .GetRepositoryByEntity<Company>()
                    .GetQueryable()
                    .FirstOrDefaultAsync(c =>
                        c.CompanyName.ToLower().Trim() == request.CompanyName.ToLower().Trim()
                        && !c.IsDeleted
                    );
 
                if (existingCompany != null)
                {
                    return BaseResponse<CompanyResponse>.ErrorResult(
                        $"Tên công ty '{request.CompanyName}' đã tồn tại trong hệ thống."
                    );
                }
                
                var userPersonName = await GetUserPersonName(currentUserId.ToString());
                _mapper.Map(request, company);
                company.LastUpdatedDate = GetLocalTime();
                company.LastUpdatedBy = userPersonName;

                await _repository.UpdateAsync(company);
                var result = await _unitOfWork.SaveChangesAsync();

                if (!result)
                    return BaseResponse<CompanyResponse>.ErrorResult("Error updating company");

                await InvalidateAllCompanyCache();

                var response = _mapper.Map<CompanyResponse>(company);
                return BaseResponse<CompanyResponse>.SuccessResult(
                    response,
                    "Công ty đã được cập nhật thành công");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating company with ID {Id}", id);
                return BaseResponse<CompanyResponse>.ErrorResult("Error updating company");
            }
        }

        public override async Task<BaseResponse<bool>> DeleteAsync(Guid id)
        {
            try
            {
                var company = await _repository.GetQueryable()
                    .Include(c => c.Organization)
                    .Include(c => c.Employees)
                    .Include(c => c.Orders)
                    .FirstOrDefaultAsync(c => c.Id == id && !c.IsDeleted);

                if (company == null)
                    return BaseResponse<bool>.ErrorResult("Company not found");

                var currentUserId = GetCurrentUserId();
                if (!await HasPermissionForCompany(company, currentUserId))
                {
                    return BaseResponse<bool>.ErrorResult("Bạn không có quyền xóa công ty này");
                }

                // Check if company has employees
                if (company.Employees.Any())
                    return BaseResponse<bool>.ErrorResult("Không thể xóa công ty khi đang có nhân viên hoạt động");

                // Check if company has active subscriptions
                if (HasActiveSubscriptions(company))
                {
                    return BaseResponse<bool>.ErrorResult("Không thể xóa công ty khi đang đăng ký gói dịch vụ");
                }

                var userPersonName = await GetUserPersonName(currentUserId.ToString());
                company.IsDeleted = true;
                company.LastUpdatedDate = GetLocalTime();
                company.LastUpdatedBy = userPersonName;

                await _repository.UpdateAsync(company);
                var result = await _unitOfWork.SaveChangesAsync();

                if (!result)
                    return BaseResponse<bool>.ErrorResult("Error deleting company");

                await InvalidateAllCompanyCache();

                return BaseResponse<bool>.SuccessResult(true, "Công ty đã xóa thành công");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in DeleteAsync for company with ID {Id}", id);
                return BaseResponse<bool>.ErrorResult("Error deleting company");
            }
        }

        public async Task<BaseResponse<List<CompanyResponse>>> GetCompaniesByOrganizationIdAsync(Guid organizationId)
        {
            try
            {
                var currentUserId = GetCurrentUserId();
                var isAdmin = IsUserAdmin();
 
                // Kiểm tra quyền truy cập
                if (!isAdmin)
                {
                    // Kiểm tra xem người dùng có phải là chủ sở hữu của tổ chức không
                    var isOwner = await _organizationRepository.GetQueryable()
                        .AnyAsync(o => o.Id == organizationId && o.UserID == currentUserId && !o.IsDeleted);
 
                    if (!isOwner)
                    {
                        // Nếu không phải chủ sở hữu, kiểm tra xem có phải là thành viên không
                        var isMember = await _organizationMemberRepository.GetQueryable()
                            .AnyAsync(m => m.OrganizationId == organizationId &&
                                           m.UserId == currentUserId &&
                                           !m.IsDeleted &&
                                           m.IsActive &&
                                           (m.MemberRole == OrganizationMemberRole.CompanyManager ||
                                            m.MemberRole == OrganizationMemberRole.LocationManager));
 
                        if (!isMember)
                        {
                            return BaseResponse<List<CompanyResponse>>.ErrorResult(
                                "Bạn không có quyền xem các công ty của tổ chức này");
                        }
                    }
                }
 
                await InvalidateCache(GetAllItemsCacheKey());
                var cacheKey = $"companies_org_{organizationId}";
                var companies = await GetFromCacheOrDatabase<List<CompanyResponse>>(
                    cacheKey,
                    async () =>
                    {
                        var organization = await _organizationRepository.GetQueryable()
                            .FirstOrDefaultAsync(o => o.Id == organizationId && !o.IsDeleted);

                        if (organization == null)
                            return null;

                        var companiesFromDb = await _repository.GetQueryable()
                            .AsSplitQuery()
                            .AsNoTracking()
                            .Include(c => c.Organization)
                            .Include(c => c.CompanyType)
                            .Include(c => c.Location)
                            .Include(c => c.Orders)
                            .ThenInclude(c => c.OrderSubscriptions)
                            .ThenInclude(c => c.Subscription)
                            .Where(c => c.OrganizationID == organizationId && !c.IsDeleted)
                            .OrderByDescending(c => c.CreatedDate)
                            .Select(c => _mapper.Map<CompanyResponse>(c))
                            .ToListAsync();

                        return companiesFromDb;
                    });

                if (companies == null)
                    return BaseResponse<List<CompanyResponse>>.ErrorResult(
                        "Tổ chức không được tìm thấy");

                return BaseResponse<List<CompanyResponse>>.SuccessResult(companies);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving companies for organization {OrganizationId}", organizationId);
                return BaseResponse<List<CompanyResponse>>.ErrorResult("Error retrieving companies");
            }
        }

        public async Task<BaseResponse<bool>> UpdateLocationAsync(Guid companyId, CreateOrUpdateLocationRequest request)
        {
            try
            {
                if (request == null)
                    throw new ArgumentNullException(nameof(request));

                var locationValidationResult = await _locationValidator.ValidateAsync(request);
                if (!locationValidationResult.IsValid)
                {
                    string errors = string.Join(", ", locationValidationResult.Errors.Select(e => e.ErrorMessage));
                    return BaseResponse<bool>.ErrorResult(errors);
                }

                var company = await _repository.GetQueryable()
                    .AsSplitQuery()
                    .AsNoTracking()
                    .Include(c => c.Organization)
                    .Include(c => c.Location)
                    .FirstOrDefaultAsync(c => c.Id == companyId && !c.IsDeleted);

                if (company == null)
                    return BaseResponse<bool>.ErrorResult("Company not found");

                var currentUserId = GetCurrentUserId();
                if (!await HasPermissionForCompany(company, currentUserId))
                {
                    return BaseResponse<bool>.ErrorResult(
                        "Bạn không có quyền cập nhật địa điểm của công ty");
                }

                var userPersonName = await GetUserPersonName(currentUserId.ToString());
                var currentTime = GetLocalTime();

                if (company.Location == null)
                {
                    // Create new location
                    var location = _mapper.Map<Location>(request);
                    location.Code = GenerateCode(typeof(Location).Name.ToUpper());
                    location.CompanyID = companyId;
                    location.CreatedDate = currentTime;
                    location.CreatedBy = userPersonName;
                    location.LastUpdatedDate = currentTime;
                    location.LastUpdatedBy = userPersonName;

                    await _locationRepository.AddAsync(location);
                }
                else
                {
                    // Update existing location
                    _mapper.Map(request, company.Location);
                    company.Location.LastUpdatedDate = currentTime;
                    company.Location.LastUpdatedBy = userPersonName;

                    _locationRepository.Update(company.Location);
                }

                var result = await _unitOfWork.SaveChangesAsync();
                if (!result)
                    return BaseResponse<bool>.ErrorResult("Error updating location");

                await InvalidateAllCompanyCache();

                return BaseResponse<bool>.SuccessResult(true, "Location updated successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating location for company with ID {CompanyId}", companyId);
                return BaseResponse<bool>.ErrorResult("Error updating location");
            }
        }

        public async Task<BaseResponse<List<CompanyExpiryResponse>>> GetCompanyByOrganizationIdWithExpiryAsync(
            Guid organizationId)
        {
            try
            {
                await InvalidateCache(GetAllItemsCacheKey());
                var currentUserId = GetCurrentUserId();
                if (!await HasPermissionForOrganization(organizationId, currentUserId))
                {
                    return BaseResponse<List<CompanyExpiryResponse>>.ErrorResult(
                        "Bạn không có quyền xem công ty của tổ chức này");
                }

                var today = DateTime.UtcNow;
                var companies = await _repository.GetQueryable()
                    .AsSplitQuery()
                    .AsNoTracking()
                    .Include(c => c.Organization)
                    .Include(c => c.CompanyType)
                    .Include(c => c.Location)
                    .Include(c => c.Orders)
                    .ThenInclude(o => o.OrderSubscriptions)
                    .ThenInclude(os => os.Subscription)
                    .Include(c => c.Orders)
                    .ThenInclude(o => o.Payment)
                    .Where(c => c.OrganizationID == organizationId && !c.IsDeleted)
                    .ToListAsync();

                var filteredCompanies = FilterCompaniesWithExpiringSubscriptions(companies, today);
                if (!filteredCompanies.Any())
                {
                    return BaseResponse<List<CompanyExpiryResponse>>.SuccessResult(new List<CompanyExpiryResponse>());
                }

                var deviceFeature = await _unitOfWork
                    .GetRepository<IFeaturePricingRepository>()
                    .GetQueryable()
                    .FirstOrDefaultAsync(fp => fp.FeatureType == FeatureType.Device && !fp.IsDeleted);

                if (deviceFeature == null)
                {
                    return BaseResponse<List<CompanyExpiryResponse>>.ErrorResult(
                        "Không thể tính giá hàng tháng vì thiếu thông tin FeaturePricing cho thiết bị.");
                }

                List<CompanyExpiryResponse> responses;
                try
                {
                    responses = _mapper.Map<List<CompanyExpiryResponse>>(filteredCompanies,
                        opts => { opts.Items["DevicePrice"] = deviceFeature.Price; });
                }
                catch (AutoMapperMappingException ex)
                {
                    return BaseResponse<List<CompanyExpiryResponse>>.ErrorResult(
                        "Lỗi khi ánh xạ dữ liệu công ty. Vui lòng liên hệ hỗ trợ.");
                }

                return BaseResponse<List<CompanyExpiryResponse>>.SuccessResult(responses);
            }
            catch (Exception ex)
            {
                return BaseResponse<List<CompanyExpiryResponse>>.ErrorResult(
                    "Lỗi trong quá trình truy xuất danh sách công ty.");
            }
        }

        #region Helper Methods

        private async Task<CompanyType> GetCompanyTypeByEmployeeCount(int employeeCount)
        {
            TypeName companyTypeName = DetermineCompanyType(employeeCount);

            return await _companyTypeRepository.GetQueryable()
                .FirstOrDefaultAsync(ct => ct.TypeName == companyTypeName);
        }

        private ClaimsPrincipal GetAuthenticatedUser()
        {
            var user = _httpContextAccessor.HttpContext?.User;
            if (user == null || !user.Identity.IsAuthenticated)
            {
                _logger.LogWarning("User is null or not authenticated");
                throw new UnauthorizedAccessException("User not authenticated");
            }

            return user;
        }

        private TypeName DetermineCompanyType(int employeeCount)
        {
            if (employeeCount <= 100)
                return TypeName.SMALL;
            else if (employeeCount <= 500)
                return TypeName.MEDIUM;
            else if (employeeCount <= 1000)
                return TypeName.LARGE;
            else
                return TypeName.ENTERPRISE;
        }

        private bool IsUserAdmin()
        {
            try
            {
                var user = GetAuthenticatedUser();
                return user.IsInRole("ADMIN");
            }
            catch (UnauthorizedAccessException)
            {
                return false;
            }
        }

        public async Task<bool> HasCompanyManagerPermission(Guid companyId)
        {
            try
            {
                var currentUserId = GetCurrentUserId();

                // Kiểm tra người dùng có phải admin không
                var isAdmin = IsUserAdmin();
                if (isAdmin)
                {
                    return true;
                }

                // Lấy thông tin company để biết thuộc organization nào
                var company = await _unitOfWork.GetRepositoryByEntity<Company>().GetQueryable()
                    .FirstOrDefaultAsync(c => c.Id == companyId && !c.IsDeleted);

                if (company == null)
                {
                    return false;
                }

                // Kiểm tra người dùng có phải chủ sở hữu của tổ chức không
                var organizationId = company.OrganizationID;
                var isOwner = await _unitOfWork.GetRepositoryByEntity<Organization>().GetQueryable()
                    .AnyAsync(o => o.Id == organizationId && o.UserID == currentUserId && !o.IsDeleted);

                if (isOwner)
                {
                    return true;
                }

                // Kiểm tra người dùng có phải là CompanyManager của tổ chức không
                var isCompanyManager = await _unitOfWork.GetRepositoryByEntity<OrganizationMember>().GetQueryable()
                    .AnyAsync(m => m.OrganizationId == organizationId
                                   && m.UserId == currentUserId
                                   && m.IsActive
                                   && !m.IsDeleted
                                   && m.MemberRole == OrganizationMemberRole.CompanyManager);

                return isCompanyManager;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private async Task<bool> HasAccessToOrganization(Guid organizationId)
        {
            try
            {
                var currentUserId = GetCurrentUserId();

                // Kiểm tra xem người dùng có phải admin không
                if (IsUserAdmin())
                    return true;

                // Kiểm tra xem người dùng có phải chủ sở hữu của tổ chức không
                var isOwner = await _organizationRepository.GetQueryable()
                    .AnyAsync(o => o.Id == organizationId && o.UserID == currentUserId && !o.IsDeleted);

                if (isOwner)
                    return true;

                // Kiểm tra xem người dùng có phải là CompanyManager hoặc LocationManager của tổ chức không
                return await _organizationMemberRepository.GetQueryable()
                    .AnyAsync(m => m.OrganizationId == organizationId &&
                                   m.UserId == currentUserId &&
                                   m.IsActive &&
                                   !m.IsDeleted &&
                                   (m.MemberRole == OrganizationMemberRole.CompanyManager ||
                                    m.MemberRole == OrganizationMemberRole.LocationManager));
            }
            catch (Exception)
            {
                return false;
            }
        }

        public async Task<bool> HasLocationManagerPermission(Guid locationId)
        {
            try
            {
                var currentUserId = GetCurrentUserId();

                // Kiểm tra người dùng có phải admin không
                var isAdmin = IsUserAdmin();
                if (isAdmin)
                {
                    return true;
                }

                // Lấy thông tin location để biết thuộc company và organization nào
                var location = await _unitOfWork.GetRepositoryByEntity<Location>().GetQueryable()
                    .Include(l => l.Company)
                    .FirstOrDefaultAsync(l => l.Id == locationId && !l.IsDeleted);

                if (location == null)
                {
                    return false;
                }

                // Kiểm tra người dùng có phải chủ sở hữu của tổ chức không
                var organizationId = location.Company.OrganizationID;
                var isOwner = await _unitOfWork.GetRepositoryByEntity<Organization>().GetQueryable()
                    .AnyAsync(o => o.Id == organizationId && o.UserID == currentUserId && !o.IsDeleted);

                if (isOwner)
                {
                    return true;
                }

                // Kiểm tra người dùng có phải là LocationManager hoặc CompanyManager của tổ chức không
                var hasManagerRole = await _unitOfWork.GetRepositoryByEntity<OrganizationMember>().GetQueryable()
                    .AnyAsync(m => m.OrganizationId == organizationId
                                   && m.UserId == currentUserId
                                   && m.IsActive
                                   && !m.IsDeleted
                                   && (m.MemberRole == OrganizationMemberRole.LocationManager
                                       || m.MemberRole == OrganizationMemberRole.CompanyManager));

                return hasManagerRole;
            }
            catch (Exception)
            {
                return false;
            }
        }

        public async Task<Company> GetCompanyByNameAsync(string companyName)
        {
            return await _unitOfWork
                .GetRepository<ICompanyRepository>()
                .GetQueryable()
                .FirstOrDefaultAsync(c => c.CompanyName == companyName && !c.IsDeleted);
        }

        private IQueryable<Company> BuildBaseQuery()
        {
            return _repository.GetQueryable()
                .AsSplitQuery()
                .Include(c => c.Organization)
                .Include(c => c.CompanyType)
                .Include(c => c.Location)
                .Include(c => c.Orders.Where(o =>
                    o.EndDate > DateTime.UtcNow && o.OrderStatus == OrderStatus.COMPLETED))
                .ThenInclude(o => o.OrderSubscriptions)
                .ThenInclude(os => os.Subscription);
        }

        private IQueryable<Company> ApplySearchFilter(IQueryable<Company> query, string searchTerm)
        {
            searchTerm = searchTerm.Trim().ToLower();
            return query.Where(c =>
                c.CompanyName.ToLower().Contains(searchTerm) ||
                c.CompanyType.TypeName.ToString().ToLower().Contains(searchTerm) ||
                (c.Location != null && (
                    c.Location.City.ToLower().Contains(searchTerm) ||
                    c.Location.District.ToLower().Contains(searchTerm) ||
                    c.Location.Address.ToLower().Contains(searchTerm)
                ))
            );
        }

        private IQueryable<Company> ApplySorting(IQueryable<Company> query, string orderBy)
        {
            if (string.IsNullOrWhiteSpace(orderBy))
            {
                return query.OrderByDescending(c => c.CreatedDate);
            }

            var orderParams = orderBy.Split(' ');
            var propertyName = orderParams[0];
            var isDescending = orderParams.Length > 1 &&
                               orderParams[1].Equals("desc", StringComparison.OrdinalIgnoreCase);

            return propertyName.ToLower() switch
            {
                "companyname" => isDescending
                    ? query.OrderByDescending(c => c.CompanyName)
                    : query.OrderBy(c => c.CompanyName),
                "companytypeid" => isDescending
                    ? query.OrderByDescending(c => c.CompanyType.TypeName)
                    : query.OrderBy(c => c.CompanyType.TypeName),
                "location.city" => isDescending
                    ? query.OrderByDescending(c => c.Location.City)
                    : query.OrderBy(c => c.Location.City),
                "createddate" => isDescending
                    ? query.OrderByDescending(c => c.CreatedDate)
                    : query.OrderBy(c => c.CreatedDate),
                _ => query.OrderByDescending(c => c.CreatedDate) // Default sort
            };
        }

        private List<Company> FilterCompaniesWithExpiringSubscriptions(List<Company> companies, DateTime today)
        {
            return companies
                .Where(c =>
                    !c.Orders.Any() ||
                    (c.Orders.All(o =>
                        o.OrderStatus == OrderStatus.PENDING ||
                        o.OrderStatus == OrderStatus.CANCELLED)) ||
                    (c.Orders.Any(o => o.OrderStatus == OrderStatus.COMPLETED &&
                                       o.EndDate.HasValue &&
                                       o.EndDate.Value.AddDays(-3) <= today &&
                                       o.EndDate >= today) &&
                     c.Orders.All(o =>
                         o.OrderStatus !=
                         OrderStatus.COMPLETED ||
                         (o.EndDate.HasValue &&
                          o.EndDate.Value.AddDays(-3) <= today &&
                          o.EndDate >= today)))
                )
                .ToList();
        }

        private bool HasActiveSubscriptions(Company company)
        {
            return company.Orders.Any(o =>
                o.OrderStatus == OrderStatus.COMPLETED &&
                o.EndDate.HasValue &&
                o.EndDate.Value > DateTime.UtcNow);
        }

        private async Task<List<Guid>> GetOrganizationsWhereUserIsCompanyManager(
            Guid userId,
            CancellationToken cancellationToken = default)
        {
            return await _organizationMemberRepository.GetQueryable()
                .Where(m => m.UserId == userId &&
                            m.IsActive &&
                            !m.IsDeleted &&
                            (m.MemberRole == OrganizationMemberRole.CompanyManager ||
                             m.MemberRole == OrganizationMemberRole.LocationManager))
                .Select(m => m.OrganizationId)
                .ToListAsync(cancellationToken);
        }

        private async Task<bool> HasPermissionForCompany(Company company, Guid userId)
        {
            // Check if user is admin
            if (IsUserAdmin())
                return true;

            // Check if user is the owner of the organization
            var isOwner = await _organizationRepository.GetQueryable()
                .AnyAsync(o => o.Id == company.OrganizationID && o.UserID == userId && !o.IsDeleted);

            if (isOwner)
                return true;

            // Check if user is a member of the organization with appropriate role
            return await _organizationMemberRepository.GetQueryable()
                .AnyAsync(m => m.OrganizationId == company.OrganizationID &&
                               m.UserId == userId &&
                               m.IsActive &&
                               !m.IsDeleted &&
                               (m.MemberRole == OrganizationMemberRole.CompanyManager ||
                                m.MemberRole == OrganizationMemberRole.LocationManager));
        }

        private async Task<bool> HasPermissionForOrganization(Guid organizationId, Guid userId,
            bool checkViewPermission = true)
        {
            // Check if user is admin
            if (IsUserAdmin())
                return true;

            // Check if user is the owner of the organization
            var isOwner = await _organizationRepository.GetQueryable()
                .AnyAsync(o => o.Id == organizationId && o.UserID == userId && !o.IsDeleted);

            if (isOwner)
                return true;

            // Check if user is a member of the organization
            var query = _organizationMemberRepository.GetQueryable()
                .Where(m => m.OrganizationId == organizationId &&
                            m.UserId == userId &&
                            m.IsActive &&
                            !m.IsDeleted);

            if (checkViewPermission)
            {
                // Quyền xem - cần là LocationManager hoặc CompanyManager
                return await query.AnyAsync(m =>
                    m.MemberRole == OrganizationMemberRole.CompanyManager ||
                    m.MemberRole == OrganizationMemberRole.LocationManager);
            }
            else
            {
                // Quyền chỉnh sửa/xóa - chỉ cho CompanyManager
                return await query.AnyAsync(m => m.MemberRole == OrganizationMemberRole.CompanyManager);
            }
        }

        private Guid GetCurrentUserId()
        {
            return Guid.Parse(UserHelper.GetCurrentUserId(_httpContextAccessor.HttpContext));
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

        private async Task InvalidateAllCompanyCache()
        {
            await InvalidateCache(GetAllItemsCacheKey());
            await InvalidatePagedCache();

            // Also invalidate organization-specific caches
            var organizations = await _organizationRepository.GetQueryable()
                .Select(o => o.Id)
                .ToListAsync();

            foreach (var orgId in organizations)
            {
                await InvalidateCache($"companies_org_{orgId}");
            }
        }

        protected override Expression<Func<Company, bool>> BuildSearchTermFilter(string searchTerm)
        {
            return c => EF.Functions.Like(c.CompanyName ?? "", $"%{searchTerm}%");
        }

        private IQueryable<Company> ApplyOrdering(IQueryable<Company> query, string propertyName, bool isDescending)
        {
            return propertyName.ToLower() switch
            {
                "companyname" => isDescending
                    ? query.OrderByDescending(c => c.CompanyName)
                    : query.OrderBy(c => c.CompanyName),
                "companytypeid" => isDescending
                    ? query.OrderByDescending(c => c.CompanyType.TypeName)
                    : query.OrderBy(c => c.CompanyType.TypeName),
                "location.city" => isDescending
                    ? query.OrderByDescending(c => c.Location.City)
                    : query.OrderBy(c => c.Location.City),
                "createddate" => isDescending
                    ? query.OrderByDescending(c => c.CreatedDate)
                    : query.OrderBy(c => c.CreatedDate),
                _ => query.OrderByDescending(c => c.CreatedDate) // Default sort
            };
        }

        #endregion
    }
}