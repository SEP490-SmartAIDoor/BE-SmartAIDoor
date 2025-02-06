using System.Transactions;
using AutoMapper;
using BusinessLogicLayer.Helpers;
using BusinessLogicLayer.Models.Requests.CompanyRequest;
using BusinessLogicLayer.Models.Responses.CompanyResponse;
using BusinessLogicLayer.ServiceContracts;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks.Interfaces;

namespace BusinessLogicLayer.Services
{
    public class CompanyService
        : BaseService<Company, CompanyResponse, CreateOrUpdateCompanyRequest>,
            ICompanyService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly IHttpContextAccessor _httpContextAccessor;

        private readonly ILogger<
            BaseService<Company, CompanyResponse, CreateOrUpdateCompanyRequest>
        > _logger;

        public CompanyService(
            IUnitOfWork unitOfWork,
            IMapper mapper,
            ILogger<BaseService<Company, CompanyResponse, CreateOrUpdateCompanyRequest>> logger,
            IHttpContextAccessor httpContextAccessor
        )
            : base(unitOfWork, mapper, logger)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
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
                    _logger.LogError($"CompanyType not found for TypeName: {companyTypeName}. Check if CompanyType table is populated.");
                    return BaseResponse<CompanyResponse>.ErrorResult($"Company type '{companyTypeName}' not found in database.");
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

        public override async Task<BaseResponse<List<CompanyResponse>>> GetAllAsync(
            CancellationToken cancellationToken = default
        )
        {
            try
            {
                var currentUserId = UserHelper.GetCurrentUserId(_httpContextAccessor.HttpContext);
                var currentUserRole = _httpContextAccessor.HttpContext.User.FindFirst("r")?.Value;

                var query = _unitOfWork
                    .GetRepositoryByEntity<Company>()
                    .GetQueryable()
                    .Include(c => c.Organization)
                    .Include(c => c.CompanyType)
                    .Include(c => c.Location)
                    .Where(c => !c.IsDeleted);

                // If not admin, only show companies from user's organizations
                if (currentUserRole != "ADMIN")
                {
                    query = query.Where(c => c.Organization.UserID == Guid.Parse(currentUserId));
                }

                var companies = await query.ToListAsync(cancellationToken);
                var responses = _mapper.Map<List<CompanyResponse>>(companies);

                return BaseResponse<List<CompanyResponse>>.SuccessResult(responses);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving companies");
                return BaseResponse<List<CompanyResponse>>.ErrorResult(
                    "Error retrieving companies"
                );
            }
        }

public override async Task<BaseResponse<CompanyResponse>> UpdateAsync(
    Guid id,
    CreateOrUpdateCompanyRequest request
)
{
    try
    {
        var currentUserId = UserHelper.GetCurrentUserId(_httpContextAccessor.HttpContext);
        var currentUserRole = _httpContextAccessor.HttpContext.User.FindFirst("r")?.Value;
        var userPersonName = await GetUserPersonName(currentUserId);

        // Get existing company with organization
        var companyRepository = _unitOfWork.GetRepositoryByEntity<Company>();
        var company = await companyRepository
            .GetQueryable()
            .Include(c => c.Organization)
            .FirstOrDefaultAsync(c => c.Id == id && !c.IsDeleted);

        if (company == null)
        {
            return BaseResponse<CompanyResponse>.ErrorResult("Company not found");
        }

        // Check permissions
        if (currentUserRole != "ADMIN" && company.Organization.UserID != Guid.Parse(currentUserId))
        {
            return BaseResponse<CompanyResponse>.ErrorResult(
                "You don't have permission to update this company"
            );
        }

        // Determine CompanyType based on updated EmployeeCount
        TypeName companyTypeName = DetermineCompanyType(request.EmployeeCount);

        // Fetch the corresponding CompanyType from the database
        var companyType = await _unitOfWork
            .GetRepositoryByEntity<CompanyType>()
            .GetQueryable()
            .FirstOrDefaultAsync(ct => ct.TypeName == companyTypeName && !ct.IsDeleted);

        if (companyType == null)
        {
            return BaseResponse<CompanyResponse>.ErrorResult("Company type not found");
        }

        // Update company details
        company.CompanyName = request.CompanyName;
        company.CompanyTypeID = companyType.Id;
        company.LastUpdatedBy = userPersonName;
        company.LastUpdatedDate = DateTime.UtcNow;

        companyRepository.Update(company);
        await _unitOfWork.SaveChangesAsync();

        var response = _mapper.Map<CompanyResponse>(company);
        return BaseResponse<CompanyResponse>.SuccessResult(response, "Company updated successfully");
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, "Error updating company");
        return BaseResponse<CompanyResponse>.ErrorResult("Internal server error");
    }
}


        public override async Task<BaseResponse<bool>> DeleteAsync(Guid id)
        {
            try
            {
                var currentUserId = UserHelper.GetCurrentUserId(_httpContextAccessor.HttpContext);
                var currentUserRole = _httpContextAccessor.HttpContext.User.FindFirst("r")?.Value;
                var userPersonName = await GetUserPersonName(currentUserId);

                var company = await _unitOfWork
                    .GetRepositoryByEntity<Company>()
                    .GetQueryable()
                    .Include(c => c.Organization)
                    .FirstOrDefaultAsync(c => c.Id == id && !c.IsDeleted);

                if (company == null)
                {
                    return BaseResponse<bool>.ErrorResult("Company not found");
                }

                if (
                    currentUserRole != "ADMIN"
                    && company.Organization.UserID != Guid.Parse(currentUserId)
                )
                {
                    return BaseResponse<bool>.ErrorResult(
                        "You don't have permission to delete this company"
                    );
                }

                company.IsDeleted = true;
                company.LastUpdatedBy = userPersonName;
                company.LastUpdatedDate = DateTime.UtcNow;

                _unitOfWork.GetRepositoryByEntity<Company>().Update(company);
                await _unitOfWork.SaveChangesAsync();

                return BaseResponse<bool>.SuccessResult(true, "Company deleted successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting company");
                return BaseResponse<bool>.ErrorResult("Internal server error");
            }
        }

        public async Task<BaseResponse<List<CompanyResponse>>> GetCompaniesByOrganizationIdAsync(
            Guid organizationId
        )
        {
            try
            {
                var currentUserId = UserHelper.GetCurrentUserId(_httpContextAccessor.HttpContext);
                var currentUserRole = _httpContextAccessor.HttpContext.User.FindFirst("r")?.Value;

                // First check if organization exists and user has permission
                var organization = await _unitOfWork
                    .GetRepositoryByEntity<Organization>()
                    .GetQueryable()
                    .FirstOrDefaultAsync(o => o.Id == organizationId && !o.IsDeleted);

                if (organization == null)
                {
                    return BaseResponse<List<CompanyResponse>>.ErrorResult(
                        "Organization not found"
                    );
                }

                // Check permission if not admin
                if (currentUserRole != "ADMIN" && organization.UserID != Guid.Parse(currentUserId))
                {
                    return BaseResponse<List<CompanyResponse>>.ErrorResult(
                        "You don't have permission to view companies for this organization"
                    );
                }

                // Get companies with related data
                var companies = await _unitOfWork
                    .GetRepositoryByEntity<Company>()
                    .GetQueryable()
                    .Include(c => c.Organization)
                    .Include(c => c.CompanyType)
                    .Include(c => c.Location)
                    .Where(c => c.OrganizationID == organizationId && !c.IsDeleted)
                    .ToListAsync();

                var responses = _mapper.Map<List<CompanyResponse>>(companies);
                return BaseResponse<List<CompanyResponse>>.SuccessResult(responses);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error retrieving companies for organization {OrganizationId}",
                    organizationId
                );
                return BaseResponse<List<CompanyResponse>>.ErrorResult(
                    "Error retrieving companies"
                );
            }
        }
    }
}