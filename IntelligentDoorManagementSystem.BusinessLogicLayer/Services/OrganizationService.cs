using System.Linq.Expressions;
using AutoMapper;
using BusinessLogicLayer.Helpers;
using BusinessLogicLayer.ServiceContracts;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Requests.OrganizationRequest;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.OrganizationResponse;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks.Interfaces;

namespace BusinessLogicLayer.Services
{
    public class OrganizationService
        : BaseService<Organization, OrganizationResponse, CreateOrUpdateOrganizationRequest>,
            IOrganizationService
    {
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IUnitOfWork _unitOfWork;

        public OrganizationService(
            IUnitOfWork unitOfWork,
            IMapper mapper,
            ILogger<
                BaseService<Organization, OrganizationResponse, CreateOrUpdateOrganizationRequest>
            > logger,
            IHttpContextAccessor httpContextAccessor
        )
            : base(unitOfWork, mapper, logger)
        {
            _unitOfWork = unitOfWork;
            _httpContextAccessor = httpContextAccessor;
        }

        public override async Task<BaseResponse<OrganizationResponse>> CreateAsync(
            CreateOrUpdateOrganizationRequest request
        )
        {
            try
            {
                var currentUserId = UserHelper.GetCurrentUserId(_httpContextAccessor.HttpContext);
                var userPersonName = await GetUserPersonName(currentUserId);

                var organization = _mapper.Map<Organization>(request);

                organization.CreatedBy = userPersonName;
                organization.LastUpdatedBy = userPersonName;
                organization.CreatedDate = DateTime.UtcNow;
                organization.LastUpdatedDate = DateTime.UtcNow;
                organization.IsDeleted = false;
                organization.Code = GenerateCode(typeof(Organization).Name.ToUpper());

                organization.UserID = Guid.Parse(currentUserId);

                await _unitOfWork.GetRepositoryByEntity<Organization>().AddAsync(organization);
                await _unitOfWork.SaveChangesAsync();

                var response = _mapper.Map<OrganizationResponse>(organization);

                return BaseResponse<OrganizationResponse>.SuccessResult(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating organization");
                return BaseResponse<OrganizationResponse>.ErrorResult("Internal server error");
            }
        }

        public override async Task<BaseResponse<OrganizationResponse>> UpdateAsync(
            Guid id,
            CreateOrUpdateOrganizationRequest request
        )
        {
            try
            {
                var currentUserId = UserHelper.GetCurrentUserId(_httpContextAccessor.HttpContext);
                var currentUserRole = _httpContextAccessor.HttpContext.User.FindFirst("r")?.Value;
                var userPersonName = await GetUserPersonName(currentUserId);

                var organization = await _unitOfWork
                    .GetRepositoryByEntity<Organization>()
                    .GetQueryable()
                    .FirstOrDefaultAsync(o => o.Id == id && !o.IsDeleted);

                if (organization == null)
                {
                    return BaseResponse<OrganizationResponse>.ErrorResult("Organization not found");
                }

                // Allow update if user is ADMIN or if they own the organization
                if (currentUserRole != "ADMIN" && organization.UserID != Guid.Parse(currentUserId))
                {
                    return BaseResponse<OrganizationResponse>.ErrorResult(
                        "You don't have permission to update this organization"
                    );
                }

                organization.OrganizationName = request.OrganizationName;
                organization.Status = request.Status;
                organization.Address = request.Address;
                organization.Email = request.Email;
                organization.PhoneNumber = request.PhoneNumber;
                organization.TaxCode = request.TaxCode;
                organization.LastUpdatedBy = userPersonName;
                organization.LastUpdatedDate = DateTime.UtcNow;

                _unitOfWork.GetRepositoryByEntity<Organization>().Update(organization);
                await _unitOfWork.SaveChangesAsync();

                var response = _mapper.Map<OrganizationResponse>(organization);
                return BaseResponse<OrganizationResponse>.SuccessResult(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating organization");
                return BaseResponse<OrganizationResponse>.ErrorResult("Internal server error");
            }
        }

        public override async Task<BaseResponse<bool>> DeleteAsync(Guid id)
        {
            try
            {
                var currentUserId = UserHelper.GetCurrentUserId(_httpContextAccessor.HttpContext);
                var currentUserRole = _httpContextAccessor.HttpContext.User.FindFirst("r")?.Value;

                var organization = await _unitOfWork
                    .GetRepositoryByEntity<Organization>()
                    .GetQueryable()
                    .FirstOrDefaultAsync(o => o.Id == id && !o.IsDeleted);

                if (organization == null)
                {
                    return BaseResponse<bool>.ErrorResult("Organization not found");
                }

                // Allow deletion if user is ADMIN or if they own the organization
                if (currentUserRole != "ADMIN" && organization.UserID != Guid.Parse(currentUserId))
                {
                    return BaseResponse<bool>.ErrorResult(
                        "You don't have permission to delete this organization"
                    );
                }

                var userPersonName = await GetUserPersonName(currentUserId);
                organization.IsDeleted = true;
                organization.LastUpdatedBy = userPersonName;
                organization.LastUpdatedDate = DateTime.UtcNow;

                _unitOfWork.GetRepositoryByEntity<Organization>().Update(organization);
                await _unitOfWork.SaveChangesAsync();

                return BaseResponse<bool>.SuccessResult(true, "Organization deleted successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting organization");
                return BaseResponse<bool>.ErrorResult("Internal server error");
            }
        }

        public override async Task<BaseResponse<bool>> DeleteRangeAsync(List<Guid> ids)
        {
            try
            {
                var currentUserId = UserHelper.GetCurrentUserId(_httpContextAccessor.HttpContext);
                var currentUserRole = _httpContextAccessor.HttpContext.User.FindFirst("r")?.Value;

                var organizations = await _unitOfWork
                    .GetRepositoryByEntity<Organization>()
                    .GetQueryable()
                    .Where(o => ids.Contains(o.Id) && !o.IsDeleted)
                    .ToListAsync();

                if (!organizations.Any())
                {
                    return BaseResponse<bool>.ErrorResult("No organizations found");
                }

                if (currentUserRole != "ADMIN")
                {
                    var currentUserGuid = Guid.Parse(currentUserId);
                    var unauthorizedOrgs = organizations
                        .Where(o => o.UserID != currentUserGuid)
                        .ToList();
                    if (unauthorizedOrgs.Any())
                    {
                        return BaseResponse<bool>.ErrorResult(
                            "You don't have permission to delete one or more organizations"
                        );
                    }
                }

                var userPersonName = await GetUserPersonName(currentUserId);
                foreach (var organization in organizations)
                {
                    organization.IsDeleted = true;
                    organization.LastUpdatedBy = userPersonName;
                    organization.LastUpdatedDate = DateTime.UtcNow;
                }

                _unitOfWork.GetRepositoryByEntity<Organization>().UpdateRange(organizations);
                await _unitOfWork.SaveChangesAsync();

                return BaseResponse<bool>.SuccessResult(true, "Organizations deleted successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting organizations");
                return BaseResponse<bool>.ErrorResult("Internal server error");
            }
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

        public override async Task<BaseResponse<List<OrganizationResponse>>> GetAllAsync(
            CancellationToken cancellationToken = default
        )
        {
            try
            {
                var currentUserId = UserHelper.GetCurrentUserId(_httpContextAccessor.HttpContext);
                var currentUserRole = _httpContextAccessor.HttpContext.User.FindFirst("r")?.Value;

                var query = _unitOfWork
                    .GetRepositoryByEntity<Organization>()
                    .GetQueryable()
                    .Where(o => !o.IsDeleted);

                // If not admin, filter by user's organizations
                if (currentUserRole != "ADMIN")
                {
                    query = query.Where(o => o.UserID == Guid.Parse(currentUserId));
                }

                var organizations = await query.ToListAsync(cancellationToken);
                var responses = _mapper.Map<List<OrganizationResponse>>(organizations);

                return BaseResponse<List<OrganizationResponse>>.SuccessResult(responses);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving organizations");
                return BaseResponse<List<OrganizationResponse>>.ErrorResult(
                    "Error retrieving organizations"
                );
            }
        }

        public override async Task<BaseListResponse<OrganizationResponse>> GetPagedListAsync(
            Expression<Func<Organization, bool>> filter = null,
            string orderBy = null,
            string includeProperties = null,
            int pageIndex = 1,
            int pageSize = 10,
            CancellationToken cancellationToken = default
        )
        {
            try
            {
                var currentUserId = UserHelper.GetCurrentUserId(_httpContextAccessor.HttpContext);
                var currentUserRole = _httpContextAccessor.HttpContext.User.FindFirst("r")?.Value;

                var query = _unitOfWork
                    .GetRepositoryByEntity<Organization>()
                    .GetQueryable(cancellationToken)
                    .Where(o => !o.IsDeleted);

                // If not admin, filter by user's organizations
                if (currentUserRole != "ADMIN")
                {
                    query = query.Where(o => o.UserID == Guid.Parse(currentUserId));
                }

                // Apply additional filter if provided
                if (filter != null)
                {
                    query = query.Where(filter);
                }

                // Include properties
                if (!string.IsNullOrEmpty(includeProperties))
                {
                    foreach (
                        var includeProperty in includeProperties.Split(
                            new[] { ',' },
                            StringSplitOptions.RemoveEmptyEntries
                        )
                    )
                    {
                        query = query.Include(includeProperty.Trim());
                    }
                }

                // Apply ordering if provided
                if (!string.IsNullOrEmpty(orderBy))
                {
                    // Add your ordering logic here
                }

                var totalCount = await query.CountAsync(cancellationToken);
                var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

                var items = await query
                    .Skip((pageIndex - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync(cancellationToken);

                var responses = _mapper.Map<List<OrganizationResponse>>(items);

                return BaseListResponse<OrganizationResponse>.SuccessResult(
                    data: responses,
                    totalCount: totalCount,
                    pageSize: pageSize,
                    currentPage: pageIndex
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving paged organizations");
                return BaseListResponse<OrganizationResponse>.ErrorResult(
                    "Error retrieving paged organizations"
                );
            }
        }
    }
}
