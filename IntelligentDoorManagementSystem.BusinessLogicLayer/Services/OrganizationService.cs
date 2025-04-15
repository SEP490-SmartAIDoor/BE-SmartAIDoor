using System.Linq.Expressions;
using System.Security.Claims;
using AutoMapper;
using BusinessLogicLayer.Helpers;
using BusinessLogicLayer.ServiceContracts;
using DataAccessLayer.Entities;
using DataAccessLayer.Enums;
using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Requests.OrganizationRequest;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.OrganizationResponse;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.RepositoryContracts.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks.Interfaces;

namespace BusinessLogicLayer.Services
{
    public class OrganizationService
        : BaseService<Organization, OrganizationResponse, CreateOrUpdateOrganizationRequest>,
            IOrganizationService
    {
        private readonly IUnitOfWork _unitOfWork;

        private readonly ILogger<BaseService<Organization, OrganizationResponse, CreateOrUpdateOrganizationRequest>>
            _logger;
        private readonly IDistributedCache _cache;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IValidator<CreateOrUpdateOrganizationRequest> _organizationValidator;

        public OrganizationService(
            IUnitOfWork unitOfWork,
            IMapper mapper,
            ILogger<BaseService<Organization, OrganizationResponse, CreateOrUpdateOrganizationRequest>> logger,
            IHttpContextAccessor httpContextAccessor,
            IValidator<CreateOrUpdateOrganizationRequest> organizationValidator,
            IDistributedCache cache
        ) : base(unitOfWork, mapper, logger, cache)
        {
            _unitOfWork = unitOfWork;
            _logger = logger;
            _httpContextAccessor = httpContextAccessor;
            _organizationValidator = organizationValidator;
            _cache = cache;
        }

        public override async Task<BaseResponse<List<OrganizationResponse>>> GetAllAsync(
            CancellationToken cancellationToken = default)
        {
            try
            {
                await InvalidateCache(GetAllItemsCacheKey());
                var cacheKey = GetAllItemsCacheKey();
                var organizations = await GetFromCacheOrDatabase<List<OrganizationResponse>>(
                    cacheKey,
                    async () =>
                    {
                        var currentUserId = GetCurrentUserId();
                        var isAdmin = IsUserAdmin();

                        // Lấy tất cả các tổ chức không bị xóa
                        var query = _unitOfWork.GetRepositoryByEntity<Organization>().GetQueryable()
                            .AsSplitQuery()
                            .Include(s => s.Companies)
                            .Include(s => s.Members)
                            .Where(o => !o.IsDeleted);

                        if (!isAdmin)
                        {
                            // Lấy các tổ chức mà người dùng là thành viên
                            var memberOrgIds = await _unitOfWork.GetRepositoryByEntity<OrganizationMember>()
                                .GetQueryable()
                                .Where(m => m.UserId == currentUserId && !m.IsDeleted && m.IsActive)
                                .Select(m => m.OrganizationId)
                                .ToListAsync(cancellationToken);

                            // Lấy tổ chức do người dùng tạo HOẶC người dùng là thành viên
                            query = query.Where(o => o.UserID == currentUserId || memberOrgIds.Contains(o.Id));
                        }

                        var orgs = await query
                            .OrderByDescending(o => o.CreatedDate)
                            .ToListAsync(cancellationToken);

                        // Chuyển đổi sang DTO
                        var organizationsFromDb = orgs
                            .Select(o => _mapper.Map<OrganizationResponse>(o))
                            .ToList();

                        return organizationsFromDb;
                    });

                return BaseResponse<List<OrganizationResponse>>.SuccessResult(organizations);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving organizations");
                return BaseResponse<List<OrganizationResponse>>.ErrorResult("Error retrieving organizations");
            }
        }

        public override async Task<BaseResponse<OrganizationResponse>> GetByIdAsync(Guid id)
        {
            try
            {
                await InvalidateCache(GetAllItemsCacheKey());
                // Kiểm tra quyền truy cập tổ chức - cho phép thành viên hoặc người tạo xem thông tin
                var currentUserId = GetCurrentUserId();
                var isAdmin = IsUserAdmin();

                if (!isAdmin)
                {
                    var hasAccess = await _unitOfWork.GetRepositoryByEntity<Organization>().GetQueryable()
                        .AnyAsync(o => o.Id == id && o.UserID == currentUserId && !o.IsDeleted);

                    if (!hasAccess)
                    {
                        // Nếu không phải người tạo, kiểm tra xem có phải thành viên không
                        hasAccess = await _unitOfWork.GetRepositoryByEntity<OrganizationMember>().GetQueryable()
                            .AnyAsync(m => m.OrganizationId == id && m.UserId == currentUserId &&
                                          !m.IsDeleted && m.IsActive);

                        if (!hasAccess)
                        {
                            return BaseResponse<OrganizationResponse>.ErrorResult("Bạn không có quyền truy cập tổ chức này");
                        }
                    }
                }

                var cacheKey = GetItemCacheKey(id);
                var organization = await GetFromCacheOrDatabase<OrganizationResponse>(
                    cacheKey,
                    async () =>
                    {
                        var query = _unitOfWork.GetRepositoryByEntity<Organization>().GetQueryable()
                            .AsSplitQuery()
                            .Include(o => o.Companies)
                            .Include(o => o.Members)
                            .Where(o => o.Id == id && !o.IsDeleted);

                        var organizationFromDb = await query
                            .Select(o => _mapper.Map<OrganizationResponse>(o))
                            .SingleOrDefaultAsync();

                        return organizationFromDb;
                    });

                if (organization == null)
                    return BaseResponse<OrganizationResponse>.ErrorResult("Tổ chức không tìm thấy");

                return BaseResponse<OrganizationResponse>.SuccessResult(organization);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetByIdAsync for Organization with ID {Id}", id);
                return BaseResponse<OrganizationResponse>.ErrorResult("Lỗi khi lấy thông tin tổ chức");
            }
        }

        public override async Task<BaseListResponse<OrganizationResponse>> GetPagedListAsync(
            Expression<Func<Organization, bool>> filter = null,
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

                var pagedResult = await GetFromCacheOrDatabase<BaseListResponse<OrganizationResponse>>(
                    cacheKey,
                    async () =>
                    {
                        var currentUserId = GetCurrentUserId();
                        var isAdmin = IsUserAdmin();

                        // Lấy tất cả các tổ chức không bị xóa
                        var query = _unitOfWork.GetRepositoryByEntity<Organization>().GetQueryable()
                            .AsSplitQuery()
                            .Include(o => o.Companies)
                            .Include(o => o.Members)
                            .Where(o => !o.IsDeleted);

                        if (!isAdmin)
                        {
                            // Lấy các tổ chức mà người dùng là thành viên
                            var memberOrgIds = await _unitOfWork.GetRepositoryByEntity<OrganizationMember>()
                                .GetQueryable()
                                .Where(m => m.UserId == currentUserId && !m.IsDeleted && m.IsActive)
                                .Select(m => m.OrganizationId)
                                .ToListAsync(cancellationToken);

                            // Lấy tổ chức do người dùng tạo HOẶC người dùng là thành viên
                            query = query.Where(o => o.UserID == currentUserId || memberOrgIds.Contains(o.Id));
                        }

                        if (!string.IsNullOrWhiteSpace(searchTerm))
                        {
                            searchTerm = searchTerm.Trim().ToLower();
                            var searchFilter = BuildSearchTermFilter(searchTerm);
                            if (searchFilter != null)
                            {
                                query = query.Where(searchFilter);
                            }
                        }

                        if (filter != null)
                        {
                            query = query.Where(filter);
                        }

                        var totalCount = await query.CountAsync(cancellationToken);

                        var organizations = await query
                            .OrderByDescending(o => o.CreatedDate)
                            .Skip((pageIndex - 1) * pageSize)
                            .Take(pageSize)
                            .Select(o => _mapper.Map<OrganizationResponse>(o))
                            .ToListAsync(cancellationToken);

                        return BaseListResponse<OrganizationResponse>.SuccessResult(
                            data: organizations,
                            totalCount: totalCount,
                            pageSize: pageSize,
                            currentPage: pageIndex
                        );
                    });

                return pagedResult;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetPagedListAsync for Organization");
                return BaseListResponse<OrganizationResponse>.ErrorResult("Lỗi khi lấy danh sách tổ chức");
            }
        }

        public override async Task<BaseResponse<OrganizationResponse>> CreateAsync(
            CreateOrUpdateOrganizationRequest request)
        {
            try
            {
                if (request == null)
                    throw new ArgumentNullException(nameof(request));

                var validationResult = await _organizationValidator.ValidateAsync(request);
                if (!validationResult.IsValid)
                {
                    string errors = string.Join(", ", validationResult.Errors.Select(e => e.ErrorMessage));
                    return BaseResponse<OrganizationResponse>.ErrorResult(errors);
                }

                // Kiểm tra trùng tên Organization
                var existingOrg = await _unitOfWork
                    .GetRepositoryByEntity<Organization>()
                    .GetQueryable()
                    .FirstOrDefaultAsync(o =>
                        o.OrganizationName.ToLower().Trim() == request.OrganizationName.ToLower().Trim()
                        && !o.IsDeleted
                    );

                if (existingOrg != null)
                {
                    return BaseResponse<OrganizationResponse>.ErrorResult(
                        $"Tên tổ chức '{request.OrganizationName}' đã tồn tại."
                    );
                }

                var currentUserId = GetCurrentUserId();
                var userPersonName = await GetUserPersonName(currentUserId);

                var organization = _mapper.Map<Organization>(request);
                organization.Code = GenerateCode(typeof(Organization).Name.ToUpper());
                organization.UserID = currentUserId;
                organization.CreatedDate = GetLocalTime();
                organization.CreatedBy = userPersonName;
                organization.LastUpdatedDate = GetLocalTime();
                organization.LastUpdatedBy = userPersonName;

                await _unitOfWork.GetRepositoryByEntity<Organization>().AddAsync(organization);
                var result = await _unitOfWork.SaveChangesAsync();

                if (!result)
                    return BaseResponse<OrganizationResponse>.ErrorResult("Lỗi khi lưu tổ chức.");

                await InvalidateAllOrganizationCache();

                var response = _mapper.Map<OrganizationResponse>(organization);
                return BaseResponse<OrganizationResponse>.SuccessResult(
                    response,
                    $"Tổ chức '{organization.OrganizationName}' đã được tạo thành công."
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tạo tổ chức");
                return BaseResponse<OrganizationResponse>.ErrorResult("Lỗi khi tạo tổ chức.");
            }
        }

        public override async Task<BaseResponse<OrganizationResponse>> UpdateAsync(
            Guid id,
            CreateOrUpdateOrganizationRequest request)
        {
            try
            {
                if (request == null)
                    throw new ArgumentNullException(nameof(request));

                var validationResult = await _organizationValidator.ValidateAsync(request);
                if (!validationResult.IsValid)
                {
                    string errors = string.Join(", ", validationResult.Errors.Select(e => e.ErrorMessage));
                    return BaseResponse<OrganizationResponse>.ErrorResult(errors);
                }

                var organization = await _unitOfWork.GetRepositoryByEntity<Organization>().GetQueryable()
                    .FirstOrDefaultAsync(o => o.Id == id && !o.IsDeleted);

                if (organization == null)
                    return BaseResponse<OrganizationResponse>.ErrorResult("Tổ chức không tìm thấy");

                // Chỉ cho phép chủ sở hữu hoặc admin cập nhật tổ chức
                if (!IsUserAdmin())
                {
                    var currentUserId = GetCurrentUserId();
                    if (organization.UserID != currentUserId)
                    {
                        return BaseResponse<OrganizationResponse>.ErrorResult(
                            "Bạn không có quyền cập nhật tổ chức này"
                        );
                    }
                }

                var userPersonName = await GetUserPersonName(GetCurrentUserId());
                _mapper.Map(request, organization);
                organization.LastUpdatedDate = GetLocalTime();
                organization.LastUpdatedBy = userPersonName;

                await _unitOfWork.GetRepositoryByEntity<Organization>().UpdateAsync(organization);
                var result = await _unitOfWork.SaveChangesAsync();

                if (!result)
                    return BaseResponse<OrganizationResponse>.ErrorResult("Lỗi khi cập nhật tổ chức");

                await InvalidateAllOrganizationCache();

                var response = _mapper.Map<OrganizationResponse>(organization);
                return BaseResponse<OrganizationResponse>.SuccessResult(
                    response,
                    "Tổ chức đã được cập nhật thành công"
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating organization with ID {Id}", id);
                return BaseResponse<OrganizationResponse>.ErrorResult("Lỗi khi cập nhật tổ chức");
            }
        }

        public override async Task<BaseResponse<bool>> DeleteAsync(Guid id)
        {
            try
            {
                var organization = await _unitOfWork.GetRepositoryByEntity<Organization>().GetQueryable()
                    .AsSplitQuery()
                    .Include(c => c.Companies)
                    .Include(c => c.Members)
                    .FirstOrDefaultAsync(o => o.Id == id && !o.IsDeleted);

                if (organization == null)
                    return BaseResponse<bool>.ErrorResult("Tổ chức không tìm thấy");

                // Chỉ cho phép chủ sở hữu hoặc admin xóa tổ chức
                if (!IsUserAdmin())
                {
                    var currentUserId = GetCurrentUserId();
                    if (organization.UserID != currentUserId)
                    {
                        return BaseResponse<bool>.ErrorResult(
                            "Bạn không có quyền xóa tổ chức này"
                        );
                    }
                }

                // Kiểm tra các công ty đang hoạt động
                foreach (var company in organization.Companies)
                {
                    if (!company.IsDeleted)
                    {
                        return BaseResponse<bool>.ErrorResult(
                            "Bạn không thể xóa tổ chức khi có công ty đang hoạt động"
                        );
                    }
                }

                // Đánh dấu xóa tất cả thành viên của tổ chức
                if (organization.Members != null && organization.Members.Any())
                {
                    foreach (var member in organization.Members.Where(m => !m.IsDeleted))
                    {
                        member.IsDeleted = true;
                        member.LastUpdatedDate = GetLocalTime();
                        member.LastUpdatedBy = await GetUserPersonName(GetCurrentUserId());
                    }

                    _unitOfWork.GetRepositoryByEntity<OrganizationMember>()
                        .UpdateRange(organization.Members.Where(m => !m.IsDeleted).ToList());
                }

                // Đánh dấu xóa tổ chức
                var userPersonName = await GetUserPersonName(GetCurrentUserId());
                organization.IsDeleted = true;
                organization.LastUpdatedDate = GetLocalTime();
                organization.LastUpdatedBy = userPersonName;

                await _unitOfWork.GetRepositoryByEntity<Organization>().UpdateAsync(organization);
                var result = await _unitOfWork.SaveChangesAsync();

                if (!result)
                    return BaseResponse<bool>.ErrorResult("Có lỗi khi xóa tổ chức");

                await InvalidateAllOrganizationCache();

                return BaseResponse<bool>.SuccessResult(true, "Tổ chức này đã xóa thành công");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Có lỗi xảy ra khi xóa tổ chức {Id}", id);
                return BaseResponse<bool>.ErrorResult("Lỗi khi xóa tổ chức");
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

        private async Task<string> GetUserPersonName(Guid userId)
        {
            var user = await _unitOfWork.GetRepositoryByEntity<ApplicationUser>().GetQueryable()
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null)
            {
                throw new UnauthorizedAccessException("User not found");
            }

            return user.PersonName;
        }

        private async Task InvalidateAllOrganizationCache()
        {
            await InvalidateCache(GetAllItemsCacheKey());
            await InvalidatePagedCache();
        }

        protected override Expression<Func<Organization, bool>> BuildSearchTermFilter(string searchTerm)
        {
            return o => EF.Functions.Like(o.OrganizationName ?? "", $"%{searchTerm}%") ||
                        EF.Functions.Like(o.Address ?? "", $"%{searchTerm}%") ||
                        EF.Functions.Like(o.Email ?? "", $"%{searchTerm}%") ||
                        EF.Functions.Like(o.PhoneNumber ?? "", $"%{searchTerm}%");
        }

        /// <summary>
        /// Kiểm tra người dùng có quyền truy cập tổ chức không (chủ sở hữu, admin, hoặc thành viên)
        /// </summary>
        private async Task<bool> HasAccessToOrganization(Guid organizationId)
        {
            try
            {
                var currentUserId = GetCurrentUserId();

                // Kiểm tra xem người dùng có phải admin không
                var isAdmin = IsUserAdmin();
                if (isAdmin)
                {
                    return true;
                }

                // Kiểm tra xem người dùng có phải là người tạo tổ chức không
                var isCreator = await _unitOfWork.GetRepositoryByEntity<Organization>().GetQueryable()
                    .AnyAsync(o => o.Id == organizationId && o.UserID == currentUserId && !o.IsDeleted);

                if (isCreator)
                {
                    return true;
                }

                // Kiểm tra xem người dùng có phải là thành viên của tổ chức không
                var isMember = await _unitOfWork.GetRepositoryByEntity<OrganizationMember>().GetQueryable()
                    .AnyAsync(m => m.OrganizationId == organizationId &&
                                  m.UserId == currentUserId &&
                                  m.IsActive &&
                                  !m.IsDeleted);

                return isMember;
            }
            catch
            {
                return false;
            }
        }
        #endregion
    }
}