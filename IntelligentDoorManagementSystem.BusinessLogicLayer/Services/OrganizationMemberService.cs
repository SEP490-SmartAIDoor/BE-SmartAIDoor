using AutoMapper;
using BusinessLogicLayer.Helpers;
using BusinessLogicLayer.Models.Requests.OrganizationMemberRequest;
using BusinessLogicLayer.Models.Responses.OrganzationMemberResponse;
using BusinessLogicLayer.ServiceContracts;
using DataAccessLayer.Entities;
using DataAccessLayer.Enums;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks.Interfaces;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services
{
    public class OrganizationMemberService : IOrganizationMemberService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly ILogger<OrganizationMemberService> _logger;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IDistributedCache _cache;
        private readonly IValidator<CreateOrganizationMemberRequest> _createValidator;
        private readonly IValidator<UpdateOrganizationMemberRequest> _updateValidator;

        public OrganizationMemberService(
            IUnitOfWork unitOfWork,
            IMapper mapper,
            ILogger<OrganizationMemberService> logger,
            IHttpContextAccessor httpContextAccessor,
            IDistributedCache cache,
            IValidator<CreateOrganizationMemberRequest> createValidator,
            IValidator<UpdateOrganizationMemberRequest> updateValidator)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _logger = logger;
            _httpContextAccessor = httpContextAccessor;
            _cache = cache;
            _createValidator = createValidator;
            _updateValidator = updateValidator;
        }

        public async Task<BaseResponse<List<OrganizationMemberResponse>>> GetAllByOrganizationIdAsync(Guid organizationId, CancellationToken cancellationToken = default)
        {
            try
            {
                // Kiểm tra quyền truy cập tổ chức
                var hasAccess = await HasAccessToOrganization(organizationId);
                if (!hasAccess)
                {
                    return BaseResponse<List<OrganizationMemberResponse>>.ErrorResult("Bạn không có quyền truy cập tổ chức này");
                }

                var cacheKey = $"organization_members_{organizationId}";
                var members = await _unitOfWork.GetRepositoryByEntity<OrganizationMember>().GetQueryable()
                    .Where(m => m.OrganizationId == organizationId && !m.IsDeleted)
                    .Include(m => m.User)
                    .Include(m => m.Organization)
                    .Select(m => _mapper.Map<OrganizationMemberResponse>(m))
                    .ToListAsync(cancellationToken);

                return BaseResponse<List<OrganizationMemberResponse>>.SuccessResult(members);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving organization members for organization ID {OrganizationId}", organizationId);
                return BaseResponse<List<OrganizationMemberResponse>>.ErrorResult("Lỗi khi lấy danh sách thành viên tổ chức");
            }
        }

        public async Task<BaseResponse<OrganizationMemberResponse>> GetByIdAsync(Guid id)
        {
            try
            {
                var member = await _unitOfWork.GetRepositoryByEntity<OrganizationMember>().GetQueryable()
                    .Where(m => m.Id == id && !m.IsDeleted)
                    .Include(m => m.User)
                    .Include(m => m.Organization)
                    .FirstOrDefaultAsync();

                if (member == null)
                {
                    return BaseResponse<OrganizationMemberResponse>.ErrorResult("Không tìm thấy thành viên");
                }

                // Kiểm tra quyền truy cập tổ chức
                var hasAccess = await HasAccessToOrganization(member.OrganizationId);
                if (!hasAccess)
                {
                    return BaseResponse<OrganizationMemberResponse>.ErrorResult("Bạn không có quyền truy cập thành viên này");
                }

                var response = _mapper.Map<OrganizationMemberResponse>(member);
                return BaseResponse<OrganizationMemberResponse>.SuccessResult(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving organization member with ID {Id}", id);
                return BaseResponse<OrganizationMemberResponse>.ErrorResult("Lỗi khi lấy thông tin thành viên");
            }
        }

        public async Task<BaseListResponse<OrganizationMemberResponse>> GetPagedListByOrganizationIdAsync(
            Guid organizationId,
            string searchTerm = null,
            string orderBy = null,
            int pageIndex = 1,
            int pageSize = 10,
            CancellationToken cancellationToken = default)
        {
            try
            {
                // Kiểm tra quyền truy cập tổ chức
                var hasAccess = await HasAccessToOrganization(organizationId);
                if (!hasAccess)
                {
                    return BaseListResponse<OrganizationMemberResponse>.ErrorResult("Bạn không có quyền truy cập tổ chức này");
                }

                var query = _unitOfWork.GetRepositoryByEntity<OrganizationMember>().GetQueryable()
                    .Where(m => m.OrganizationId == organizationId && !m.IsDeleted);

                if (!string.IsNullOrWhiteSpace(searchTerm))
                {
                    searchTerm = searchTerm.Trim().ToLower();

                    var searchUserIds = await _unitOfWork.GetRepositoryByEntity<ApplicationUser>().GetQueryable()
                        .Where(u => u.PersonName.ToLower().Contains(searchTerm) ||
                                   u.Email.ToLower().Contains(searchTerm))
                        .Select(u => u.Id)
                        .ToListAsync(cancellationToken);

                    query = query.Where(m =>
                        searchUserIds.Contains(m.UserId) ||
                        (m.Position != null && m.Position.ToLower().Contains(searchTerm)) ||
                        (m.Department != null && m.Department.ToLower().Contains(searchTerm)));
                }

                // 3. Đếm tổng số bản ghi
                var totalCount = await query.CountAsync(cancellationToken);

                // 4. Áp dụng sắp xếp
                if (string.IsNullOrWhiteSpace(orderBy))
                {
                    query = query.OrderByDescending(m => m.JoinedDate);
                }
                else
                {
                    switch (orderBy.ToLower())
                    {
                        case "name":
                            // Sắp xếp theo tên người dùng - sẽ được áp dụng sau khi lấy dữ liệu
                            query = query.OrderBy(m => m.Id); // Tạm thời giữ nguyên thứ tự
                            break;
                        case "name_desc":
                            query = query.OrderBy(m => m.Id); // Tạm thời giữ nguyên thứ tự
                            break;
                        case "department":
                            query = query.OrderBy(m => m.Department);
                            break;
                        case "department_desc":
                            query = query.OrderByDescending(m => m.Department);
                            break;
                        case "position":
                            query = query.OrderBy(m => m.Position);
                            break;
                        case "position_desc":
                            query = query.OrderByDescending(m => m.Position);
                            break;
                        case "date":
                            query = query.OrderBy(m => m.JoinedDate);
                            break;
                        case "date_desc":
                        default:
                            query = query.OrderByDescending(m => m.JoinedDate);
                            break;
                    }
                }

                var membersData = await query
                    .Skip((pageIndex - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync(cancellationToken);

                // 6. Lấy dữ liệu quan hệ
                var userIds = membersData.Select(m => m.UserId).Distinct().ToList();
                var users = await _unitOfWork.GetRepositoryByEntity<ApplicationUser>().GetQueryable()
                    .Where(u => userIds.Contains(u.Id))
                    .ToDictionaryAsync(u => u.Id, u => u, cancellationToken);

                var organizationData = await _unitOfWork.GetRepositoryByEntity<Organization>().GetQueryable()
                    .FirstOrDefaultAsync(o => o.Id == organizationId, cancellationToken);

                // 7. Ánh xạ kết quả
                var mappedMembers = membersData.Select(member =>
                {
                    var mappedMember = _mapper.Map<OrganizationMemberResponse>(member);
                    if (users.TryGetValue(member.UserId, out var user))
                    {
                        mappedMember.UserName = user.PersonName;
                        mappedMember.UserEmail = user.Email;
                    }
                    if (organizationData != null)
                    {
                        mappedMember.OrganizationName = organizationData.OrganizationName;
                    }
                    return mappedMember;
                }).ToList();

                // 8. Áp dụng sắp xếp sau khi ánh xạ nếu cần
                if (!string.IsNullOrWhiteSpace(orderBy))
                {
                    switch (orderBy.ToLower())
                    {
                        case "name":
                            mappedMembers = mappedMembers.OrderBy(m => m.UserName).ToList();
                            break;
                        case "name_desc":
                            mappedMembers = mappedMembers.OrderByDescending(m => m.UserName).ToList();
                            break;
                    }
                }

                return BaseListResponse<OrganizationMemberResponse>.SuccessResult(
                    data: mappedMembers,
                    totalCount: totalCount,
                    pageSize: pageSize,
                    currentPage: pageIndex
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving paged organization members for organization ID {OrganizationId}", organizationId);
                return BaseListResponse<OrganizationMemberResponse>.ErrorResult("Lỗi khi lấy danh sách thành viên tổ chức");
            }
        }

        public async Task<BaseResponse<OrganizationMemberResponse>> AddMemberAsync(CreateOrganizationMemberRequest request)
        {
            try
            {
                if (request == null)
                {
                    throw new ArgumentNullException(nameof(request));
                }

                ValidationResult validResult = await _createValidator.ValidateAsync(request);
                if (!validResult.IsValid)
                {
                    // gom tất cả lỗi lại thành 1 message
                    var errors = string.Join("; ", validResult.Errors.Select(e => e.ErrorMessage));
                    return BaseResponse<OrganizationMemberResponse>.ErrorResult(errors);
                }

                // Kiểm tra quyền truy cập tổ chức
                var hasAccess = await HasAccessToOrganization(request.OrganizationId);
                if (!hasAccess)
                {
                    return BaseResponse<OrganizationMemberResponse>.ErrorResult("Bạn không có quyền thêm thành viên vào tổ chức này");
                }

                // Kiểm tra người dùng cần thêm
                var user = await _unitOfWork.GetRepositoryByEntity<ApplicationUser>().GetQueryable()
                    .FirstOrDefaultAsync(u => u.Email == request.Email && !u.IsDeleted);

                if (user == null)
                {
                    return BaseResponse<OrganizationMemberResponse>.ErrorResult("Người dùng không tồn tại");
                }

                var organization = await _unitOfWork.GetRepositoryByEntity<Organization>().GetQueryable()
                    .FirstOrDefaultAsync(o => o.Id == request.OrganizationId && !o.IsDeleted);

                if (organization == null)
                {
                    return BaseResponse<OrganizationMemberResponse>.ErrorResult("Tổ chức không tồn tại");
                }

                // Ngăn chặn người dùng tự thêm chính mình vào tổ chức
                var currentUserId = GetCurrentUserId();
                if (user.Id == currentUserId)
                {
                    // Kiểm tra xem người dùng hiện tại có phải là chủ sở hữu tổ chức không
                    var isOwner = organization.UserID == currentUserId;
                    var isAdmin = await IsUserAdmin();

                    if (isOwner && !isAdmin)
                    {
                        return BaseResponse<OrganizationMemberResponse>.ErrorResult("Bạn không thể tự thêm mình vào tổ chức");
                    }
                }

                var existingMember = await _unitOfWork.GetRepositoryByEntity<OrganizationMember>().GetQueryable()
                    .FirstOrDefaultAsync(m => m.OrganizationId == request.OrganizationId && m.UserId == user.Id && !m.IsDeleted);

                if (existingMember != null)
                {
                    return BaseResponse<OrganizationMemberResponse>.ErrorResult("Người dùng đã là thành viên của tổ chức này");
                }

                var userPersonName = await GetUserPersonName(currentUserId);

                var member = new OrganizationMember
                {
                    Id = Guid.NewGuid(),
                    OrganizationId = request.OrganizationId,
                    UserId = user.Id,
                    Position = request.Position,
                    Department = request.Department,
                    MemberRole = request.MemberRole,
                    IsActive = request.IsActive,
                    Code = GenerateCode("ORG_MEMBER"),
                    JoinedDate = DateTime.Now,
                    CreatedDate = DateTime.Now,
                    CreatedBy = userPersonName,
                    LastUpdatedDate = DateTime.Now,
                    LastUpdatedBy = userPersonName,
                    IsDeleted = false
                };

                await _unitOfWork.GetRepositoryByEntity<OrganizationMember>().AddAsync(member);
                var result = await _unitOfWork.SaveChangesAsync();

                if (!result)
                {
                    return BaseResponse<OrganizationMemberResponse>.ErrorResult("Lỗi khi thêm thành viên vào tổ chức");
                }

                // Refresh the data to include navigation properties
                var addedMember = await _unitOfWork.GetRepositoryByEntity<OrganizationMember>().GetQueryable()
                    .Where(m => m.Id == member.Id)
                    .Include(m => m.User)
                    .Include(m => m.Organization)
                    .FirstOrDefaultAsync();

                var response = _mapper.Map<OrganizationMemberResponse>(addedMember);
                return BaseResponse<OrganizationMemberResponse>.SuccessResult(
                    response,
                    "Đã thêm thành viên vào tổ chức thành công"
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding member to organization");
                return BaseResponse<OrganizationMemberResponse>.ErrorResult("Lỗi khi thêm thành viên vào tổ chức");
            }
        }

        public async Task<BaseResponse<OrganizationMemberResponse>> UpdateMemberAsync(Guid id, UpdateOrganizationMemberRequest request)
        {
            try
            {
                if (request == null)
                {
                    throw new ArgumentNullException(nameof(request));
                }

                ValidationResult validationResult = await _updateValidator.ValidateAsync(request);
                if (!validationResult.IsValid)
                {
                    var errors = string.Join("; ", validationResult.Errors.Select(e => e.ErrorMessage));
                    return BaseResponse<OrganizationMemberResponse>.ErrorResult(errors);
                }

                var member = await _unitOfWork.GetRepositoryByEntity<OrganizationMember>().GetQueryable()
                    .Where(m => m.Id == id && !m.IsDeleted)
                    .Include(m => m.User)
                    .Include(m => m.Organization)
                    .FirstOrDefaultAsync();

                if (member == null)
                {
                    return BaseResponse<OrganizationMemberResponse>.ErrorResult("Không tìm thấy thành viên");
                }

                // Kiểm tra quyền truy cập tổ chức
                var hasAccess = await HasAccessToOrganization(member.OrganizationId);
                if (!hasAccess)
                {
                    return BaseResponse<OrganizationMemberResponse>.ErrorResult("Bạn không có quyền cập nhật thành viên này");
                }

                var currentUserId = GetCurrentUserId();
                var userPersonName = await GetUserPersonName(currentUserId);

                // Cập nhật thông tin thành viên
                member.Position = request.Position;
                member.Department = request.Department;
                member.IsActive = request.IsActive;
                member.MemberRole = request.MemberRole;
                member.LastUpdatedDate = DateTime.Now;
                member.LastUpdatedBy = userPersonName;

                await _unitOfWork.GetRepositoryByEntity<OrganizationMember>().UpdateAsync(member);
                var result = await _unitOfWork.SaveChangesAsync();

                if (!result)
                {
                    return BaseResponse<OrganizationMemberResponse>.ErrorResult("Lỗi khi cập nhật thông tin thành viên");
                }

                var response = _mapper.Map<OrganizationMemberResponse>(member);
                return BaseResponse<OrganizationMemberResponse>.SuccessResult(
                    response,
                    "Cập nhật thông tin thành viên thành công"
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating organization member with ID {Id}", id);
                return BaseResponse<OrganizationMemberResponse>.ErrorResult("Lỗi khi cập nhật thông tin thành viên");
            }
        }

        public async Task<BaseResponse<bool>> RemoveMemberAsync(Guid id)
        {
            try
            {
                var member = await _unitOfWork.GetRepositoryByEntity<OrganizationMember>().GetQueryable()
                    .FirstOrDefaultAsync(m => m.Id == id && !m.IsDeleted);

                if (member == null)
                {
                    return BaseResponse<bool>.ErrorResult("Không tìm thấy thành viên");
                }

                // Kiểm tra quyền truy cập tổ chức
                var hasAccess = await HasAccessToOrganization(member.OrganizationId);
                if (!hasAccess)
                {
                    return BaseResponse<bool>.ErrorResult("Bạn không có quyền xóa thành viên này");
                }

                var currentUserId = GetCurrentUserId();
                var userPersonName = await GetUserPersonName(currentUserId);

                member.IsDeleted = true;
                member.LastUpdatedDate = DateTime.Now;
                member.LastUpdatedBy = userPersonName;

                await _unitOfWork.GetRepositoryByEntity<OrganizationMember>().UpdateAsync(member);
                var result = await _unitOfWork.SaveChangesAsync();

                if (!result)
                {
                    return BaseResponse<bool>.ErrorResult("Lỗi khi xóa thành viên");
                }

                return BaseResponse<bool>.SuccessResult(true, "Đã xóa thành viên khỏi tổ chức");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error removing organization member with ID {Id}", id);
                return BaseResponse<bool>.ErrorResult("Lỗi khi xóa thành viên");
            }
        }

        public async Task<BaseResponse<bool>> RemoveMembersAsync(List<Guid> ids)
        {
            try
            {
                if (ids == null || !ids.Any())
                {
                    return BaseResponse<bool>.ErrorResult("Danh sách ID không hợp lệ");
                }

                var members = await _unitOfWork.GetRepositoryByEntity<OrganizationMember>().GetQueryable()
                    .Where(m => ids.Contains(m.Id) && !m.IsDeleted)
                    .ToListAsync();

                if (!members.Any())
                {
                    return BaseResponse<bool>.ErrorResult("Không tìm thấy thành viên nào");
                }

                // Kiểm tra quyền truy cập cho tất cả các tổ chức liên quan
                var organizationIds = members.Select(m => m.OrganizationId).Distinct().ToList();
                foreach (var orgId in organizationIds)
                {
                    var hasAccess = await HasAccessToOrganization(orgId);
                    if (!hasAccess)
                    {
                        return BaseResponse<bool>.ErrorResult("Bạn không có quyền xóa thành viên từ một hoặc nhiều tổ chức");
                    }
                }

                var currentUserId = GetCurrentUserId();
                var userPersonName = await GetUserPersonName(currentUserId);

                foreach (var member in members)
                {
                    member.IsDeleted = true;
                    member.LastUpdatedDate = DateTime.Now;
                    member.LastUpdatedBy = userPersonName;
                }

                _unitOfWork.GetRepositoryByEntity<OrganizationMember>().UpdateRange(members);
                var result = await _unitOfWork.SaveChangesAsync();

                if (!result)
                {
                    return BaseResponse<bool>.ErrorResult("Lỗi khi xóa thành viên");
                }

                return BaseResponse<bool>.SuccessResult(true, "Đã xóa thành viên khỏi tổ chức");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error removing organization members");
                return BaseResponse<bool>.ErrorResult("Lỗi khi xóa thành viên");
            }
        }

        #region Helper Methods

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
                throw new UnauthorizedAccessException("Không tìm thấy người dùng");
            }

            return user.PersonName;
        }

        private async Task<bool> HasAccessToOrganization(Guid organizationId)
        {
            try
            {
                var currentUserId = GetCurrentUserId();

                // Kiểm tra xem người dùng có phải admin không
                var isAdmin = await IsUserAdmin();
                if (isAdmin)
                {
                    return true;
                }

                // Kiểm tra xem người dùng có phải chủ sở hữu của tổ chức không
                var isOwner = await _unitOfWork.GetRepositoryByEntity<Organization>().GetQueryable()
                    .AnyAsync(o => o.Id == organizationId && o.UserID == currentUserId && !o.IsDeleted);

                if (isOwner)
                {
                    return true;
                }

                // Kiểm tra xem người dùng có phải là thành viên của tổ chức không
                var isMember = await _unitOfWork.GetRepositoryByEntity<OrganizationMember>().GetQueryable()
                    .AnyAsync(m => m.OrganizationId == organizationId && m.UserId == currentUserId && m.IsActive && !m.IsDeleted);

                return isMember;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// Kiểm tra người dùng có quyền quản lý phòng tại location không
        /// </summary>
        public async Task<bool> HasLocationManagerPermission(Guid locationId)
        {
            try
            {
                var currentUserId = GetCurrentUserId();

                // Kiểm tra người dùng có phải admin không
                var isAdmin = await IsUserAdmin();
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

        /// <summary>
        /// Kiểm tra người dùng có quyền quản lý công ty và nhân viên không
        /// </summary>
        public async Task<bool> HasCompanyManagerPermission(Guid companyId)
        {
            try
            {
                var currentUserId = GetCurrentUserId();

                // Kiểm tra người dùng có phải admin không
                var isAdmin = await IsUserAdmin();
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

        private async Task<bool> IsUserAdmin()
        {
            var currentUserId = GetCurrentUserId();

            var userRoles = await _unitOfWork.GetRepositoryByEntity<UserRole>().GetQueryable()
                .Include(ur => ur.Role)
                .Where(ur => ur.UserID == currentUserId)
                .Select(ur => ur.Role.RoleName)
                .ToListAsync();

            return userRoles.Any(r => r.Equals("ADMIN", StringComparison.OrdinalIgnoreCase));
        }

        private string GenerateCode(string prefix)
        {
            var timestamp = DateTime.Now.ToString("yyyyMMddHHmmss");
            var random = new Random().Next(1000, 9999);
            return $"{prefix}_{timestamp}_{random}";
        }

        #endregion
    }
}