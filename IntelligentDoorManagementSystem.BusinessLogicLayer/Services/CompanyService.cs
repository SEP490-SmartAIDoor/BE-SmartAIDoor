using System.Linq.Expressions;
using System.Security.Claims;
using AutoMapper;
using BusinessLogicLayer.Helpers;
using BusinessLogicLayer.Models.Requests.CompanyRequest;
using BusinessLogicLayer.Models.Requests.LocationRequest;
using BusinessLogicLayer.Models.Responses.CompanyResponse;
using BusinessLogicLayer.ServiceContracts;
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
        }

        public override async Task<BaseResponse<List<CompanyResponse>>> GetAllAsync(
            CancellationToken cancellationToken = default)
        {
            try
            {
                var cacheKey = GetAllItemsCacheKey();
                var companies = await GetFromCacheOrDatabase<List<CompanyResponse>>(
                    cacheKey,
                    async () =>
                    {
                        var query = _repository.GetQueryable()
                            .Include(c => c.Organization)
                            .Include(c => c.CompanyType)
                            .Include(c => c.Location)
                            .Where(c => !c.IsDeleted);

                        if (!IsUserAdmin())
                        {
                            var currentUserId = GetCurrentUserId();
                            query = query.Where(c => c.Organization.UserID == currentUserId);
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
                var cacheKey = GetItemCacheKey(id);
                var company = await GetFromCacheOrDatabase<CompanyResponse>(
                    cacheKey,
                    async () =>
                    {
                        var query = _repository.GetQueryable()
                            .Include(c => c.Organization)
                            .Include(c => c.CompanyType)
                            .Include(c => c.Location)
                            .Where(c => c.Id == id && !c.IsDeleted);

                        if (!IsUserAdmin())
                        {
                            var currentUserId = GetCurrentUserId();
                            query = query.Where(c => c.Organization.UserID == currentUserId);
                        }

                        var companyFromDb = await query
                            .Select(c => _mapper.Map<CompanyResponse>(c))
                            .SingleOrDefaultAsync();

                        return companyFromDb;
                    });

                if (company == null)
                    return BaseResponse<CompanyResponse>.ErrorResult("Company not found");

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
                var cacheKey = GetPagedCacheKey(pageIndex, pageSize, filter?.ToString(), orderBy, searchTerm);

                var pagedResult = await GetFromCacheOrDatabase<BaseListResponse<CompanyResponse>>(
                    cacheKey,
                    async () =>
                    {
                        var query = _repository.GetQueryable()
                            .Include(c => c.Organization)
                            .Include(c => c.CompanyType)
                            .Include(c => c.Location)
                            .Include(c => c.Orders.Where(o =>
                                o.EndDate > DateTime.UtcNow && o.OrderStatus == OrderStatus.COMPLETED))
                            .ThenInclude(o => o.OrderSubscriptions)
                            .ThenInclude(os => os.Subscription)
                            .Where(c => !c.IsDeleted);

                        if (!IsUserAdmin())
                        {
                            var currentUserId = GetCurrentUserId();
                            query = query.Where(c => c.Organization.UserID == currentUserId);
                        }

                        if (!string.IsNullOrWhiteSpace(searchTerm))
                        {
                            searchTerm = searchTerm.Trim().ToLower();
                            query = query.Where(c =>
                                c.CompanyName.ToLower().Contains(searchTerm) ||
                                c.CompanyType.TypeName.ToString().ToLower().Contains(searchTerm) ||
                                (c.Location != null && (
                                    c.Location.City.ToLower().Contains(searchTerm) ||
                                    c.Location.District.ToLower().Contains(searchTerm) ||
                                    c.Location.Address.ToLower().Contains(searchTerm)
                                ))
                            );
                        }

                        if (filter != null)
                        {
                            query = query.Where(filter);
                        }

                        var totalCount = await query.CountAsync(cancellationToken);

                        if (!string.IsNullOrWhiteSpace(orderBy))
                        {
                            var orderParams = orderBy.Split(' ');
                            var propertyName = orderParams[0];
                            var isDescending = orderParams.Length > 1 &&
                                               orderParams[1].Equals("desc", StringComparison.OrdinalIgnoreCase);

                            query = ApplyOrdering(query, propertyName, isDescending);
                        }
                        else
                        {
                            query = query.OrderByDescending(c => c.CreatedDate);
                        }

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

        public override async Task<BaseResponse<CompanyResponse>> CreateAsync(
            CreateOrUpdateCompanyRequest request
        )
        {
            try
            {
                // Get current user
                var currentUserId = UserHelper.GetCurrentUserId(_httpContextAccessor.HttpContext);
                var userPersonName = await GetUserPersonName(currentUserId);

                // Validate Organization
                var organization = await _unitOfWork
                    .GetRepositoryByEntity<Organization>()
                    .GetQueryable()
                    .FirstOrDefaultAsync(o => o.Id == request.OrganizationID && !o.IsDeleted);
                if (organization == null)
                {
                    return BaseResponse<CompanyResponse>.ErrorResult("Organization not found");
                }

                // Check if user owns the organization or is admin
                var currentUserRole = _httpContextAccessor.HttpContext.User.FindFirst("r")?.Value;
                if (currentUserRole != "ADMIN" && organization.UserID != Guid.Parse(currentUserId))
                {
                    return BaseResponse<CompanyResponse>.ErrorResult(
                        "You don't have permission to create company for this organization"
                    );
                }

                // Determine CompanyType based on EmployeeCount
                TypeName companyTypeName = DetermineCompanyType(request.EmployeeCount);

                // Fetch the corresponding CompanyType from the database
                var companyType = await _unitOfWork
                    .GetRepositoryByEntity<CompanyType>()
                    .GetQueryable()
                    .FirstOrDefaultAsync(ct => ct.TypeName == companyTypeName);

                if (companyType == null)
                {
                    _logger.LogError(
                        $"CompanyType not found for TypeName: {companyTypeName}. Check if CompanyType table is populated.");
                    return BaseResponse<CompanyResponse>.ErrorResult(
                        $"Company type '{companyTypeName}' not found in database.");
                }

                // Create company
                var company = _mapper.Map<Company>(request);
                company.Code = GenerateCode(typeof(Company).Name.ToUpper());
                company.CreatedBy = userPersonName;
                company.LastUpdatedBy = userPersonName;
                company.CreatedDate = DateTime.UtcNow;
                company.LastUpdatedDate = DateTime.UtcNow;
                company.IsDeleted = false;
                company.CompanyTypeID = companyType.Id;

                // Create location
                var location = _mapper.Map<Location>(request.Location);
                location.Code = GenerateCode(typeof(Location).Name.ToUpper());
                location.CompanyID = company.Id;
                location.CreatedBy = userPersonName;
                location.LastUpdatedBy = userPersonName;
                location.CreatedDate = DateTime.UtcNow;
                location.LastUpdatedDate = DateTime.UtcNow;
                location.IsDeleted = false;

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

                return BaseResponse<CompanyResponse>.SuccessResult(response, "Company created successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating company");
                return BaseResponse<CompanyResponse>.ErrorResult("Internal server error");
            }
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
                    .Include(c => c.Organization)
                    .FirstOrDefaultAsync(c => c.Id == id && !c.IsDeleted);

                if (company == null)
                    return BaseResponse<CompanyResponse>.ErrorResult("Company not found");

                if (!IsUserAdmin())
                {
                    var currentUserId = GetCurrentUserId();
                    if (company.Organization.UserID != currentUserId)
                    {
                        return BaseResponse<CompanyResponse>.ErrorResult(
                            "You don't have permission to update this company");
                    }
                }

                var currentUserId1 = UserHelper.GetCurrentUserId(_httpContextAccessor.HttpContext);
                var userPersonName = await GetUserPersonName(currentUserId1);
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
                    "Company updated successfully");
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
                    return BaseResponse<bool>.ErrorResult("Không tìm thấy công ty");

                if (!IsUserAdmin())
                {
                    var currentUserId = GetCurrentUserId();
                    if (company.Organization.UserID != currentUserId)
                    {
                        return BaseResponse<bool>.ErrorResult("Bạn không có quyền xóa công ty này");
                    }
                }

                if (company.Employees.Any())
                    return BaseResponse<bool>.ErrorResult("Không thể xóa công ty có nhân viên");

                if (company.Orders.Any(o =>
                        o.OrderStatus == OrderStatus.COMPLETED &&
                        o.EndDate.HasValue &&
                        o.EndDate.Value > DateTime.UtcNow))
                {
                    return BaseResponse<bool>.ErrorResult("Không thể xóa công ty có gói dịch vụ còn hiệu lực");
                }

                var currentUserId1 = UserHelper.GetCurrentUserId(_httpContextAccessor.HttpContext);
                var userPersonName = await GetUserPersonName(currentUserId1);
                company.IsDeleted = true;
                company.LastUpdatedDate = GetLocalTime();
                company.LastUpdatedBy = userPersonName;

                await _repository.UpdateAsync(company);
                var result = await _unitOfWork.SaveChangesAsync();

                if (!result)
                    return BaseResponse<bool>.ErrorResult("Lỗi khi xóa công ty");

                await InvalidateAllCompanyCache();

                return BaseResponse<bool>.SuccessResult(true, "Xóa công ty thành công");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi trong DeleteAsync cho công ty có ID {Id}", id);
                return BaseResponse<bool>.ErrorResult("Lỗi khi xóa công ty");
            }
        }

        public async Task<BaseResponse<List<CompanyResponse>>> GetCompaniesByOrganizationIdAsync(Guid organizationId)
        {
            try
            {
                var cacheKey = $"companies_org_{organizationId}";
                var companies = await GetFromCacheOrDatabase<List<CompanyResponse>>(
                    cacheKey,
                    async () =>
                    {
                        var organization = await _organizationRepository.GetQueryable()
                            .FirstOrDefaultAsync(o => o.Id == organizationId && !o.IsDeleted);

                        if (organization == null)
                            return null;

                        if (!IsUserAdmin())
                        {
                            var currentUserId = GetCurrentUserId();
                            if (organization.UserID != currentUserId)
                                return null;
                        }

                        var companiesFromDb = await _repository.GetQueryable()
                            .Include(c => c.Organization)
                            .Include(c => c.CompanyType)
                            .Include(c => c.Location)
                            .Where(c => c.OrganizationID == organizationId && !c.IsDeleted)
                            .OrderByDescending(c => c.CreatedDate)
                            .Select(c => _mapper.Map<CompanyResponse>(c))
                            .ToListAsync();

                        return companiesFromDb;
                    });

                if (companies == null)
                    return BaseResponse<List<CompanyResponse>>.ErrorResult(
                        "Organization not found or you don't have permission to view its companies");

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
                    .Include(c => c.Organization)
                    .Include(c => c.Location)
                    .FirstOrDefaultAsync(c => c.Id == companyId && !c.IsDeleted);

                if (company == null)
                    return BaseResponse<bool>.ErrorResult("Company not found");

                if (!IsUserAdmin())
                {
                    var currentUserId = GetCurrentUserId();
                    if (company.Organization.UserID != currentUserId)
                    {
                        return BaseResponse<bool>.ErrorResult(
                            "You don't have permission to update this company's location");
                    }
                }

                var currentUserId1 = UserHelper.GetCurrentUserId(_httpContextAccessor.HttpContext);
                var userPersonName = await GetUserPersonName(currentUserId1);
                var currentTime = GetLocalTime();

                if (company.Location == null)
                {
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
                var today = DateTime.UtcNow;
                var thresholdDate = today.AddDays(3);

                // Include all necessary navigation properties
                var companies = await _repository.GetQueryable()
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

                // Apply business logic filtering
                var filteredCompanies = companies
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

                var responses = _mapper.Map<List<CompanyExpiryResponse>>(filteredCompanies);

                // Log for debugging
                foreach (var company in filteredCompanies)
                {
                    _logger.LogDebug($"Company {company.CompanyName} has {company.Orders?.Count ?? 0} orders");

                    if (company.Orders != null)
                    {
                        foreach (var order in company.Orders)
                        {
                            _logger.LogDebug(
                                $"Order ID: {order.Id}, Status: {order.OrderStatus}, Subscription Count: {order.OrderSubscriptions?.Count ?? 0}");
                        }
                    }
                }

                foreach (var response in responses)
                {
                    _logger.LogDebug(
                        $"Response company {response.CompanyName} has {response.Orders?.Count ?? 0} mapped orders");
                }

                return BaseResponse<List<CompanyExpiryResponse>>.SuccessResult(responses);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetCompanyByOrganizationIdWithExpiryAsync: {Message}", ex.Message);
                return BaseResponse<List<CompanyExpiryResponse>>.ErrorResult(
                    $"Lỗi khi lấy danh sách Company: {ex.Message}");
            }
        }

        #region Helper Methods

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