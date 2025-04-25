using System.Linq.Dynamic.Core;
using System.Linq.Expressions;
using AutoMapper;
using AutoMapper.QueryableExtensions;
using BusinessLogicLayer.Helpers;
using BusinessLogicLayer.Models.Requests;
using BusinessLogicLayer.ServiceContracts;
using DataAccessLayer.Entities;
using DataAccessLayer.Enums;
using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.RoomResponse;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks.Interfaces;

namespace BusinessLogicLayer.Services;

public class RoomService : BaseService<Room, RoomResponse, RoomRequest>, IRoomService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ILogger<BaseService<Room, RoomResponse, RoomRequest>> _logger;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IValidator<RoomRequest> _validator;

    public RoomService(IUnitOfWork unitOfWork, IMapper mapper, IHttpContextAccessor httpContextAccessor,
        ILogger<BaseService<Room, RoomResponse, RoomRequest>> logger, IDistributedCache cache,
        IValidator<RoomRequest> validator) : base(unitOfWork,
        mapper, logger, cache)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _logger = logger;
        _httpContextAccessor = httpContextAccessor;
        _validator = validator;
    }

    public override async Task<BaseListResponse<RoomResponse>> GetPagedListAsync(
        Expression<Func<Room, bool>> filter = null,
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
            var pagedResult = await GetFromCacheOrDatabase<BaseListResponse<RoomResponse>>(
                cacheKey,
                async () =>
                {
                    var query = _repository.GetQueryable()
                        .Where(r => !r.IsDeleted);

                    if (!string.IsNullOrWhiteSpace(searchTerm))
                    {
                        searchTerm = searchTerm.Trim().ToLower();
                        query = query.Where(r => r.RoomNumber.ToLower().Contains(searchTerm) ||
                                                 r.Description.ToLower().Contains(searchTerm) ||
                                                 r.Floor.ToLower().Contains(searchTerm));
                    }

                    if (filter != null)
                    {
                        query = query.Where(filter);
                    }

                    query = query.Include(r => r.Location)
                        .ThenInclude(l => l.Company)
                        .ThenInclude(c => c.Organization);

                    var currentUserId = GetCurrentUserId();
                    query = query.Where(r => r.Location.Company.Organization.UserID == currentUserId);

                    if (!string.IsNullOrWhiteSpace(orderBy))
                    {
                        var sortDirection = "asc";
                        if (orderBy.Contains(" "))
                        {
                            var parts = orderBy.Split(' ');
                            orderBy = parts[0];
                            sortDirection = parts[1].ToLower() == "desc" ? "desc" : "asc";
                        }

                        query = query.OrderBy($"{orderBy} {sortDirection}");
                    }
                    else
                    {
                        query = query.OrderByDescending(r => r.CreatedDate);
                    }

                    var totalCount = await query.CountAsync(cancellationToken);

                    var items = await query
                        .Skip((pageIndex - 1) * pageSize)
                        .Take(pageSize)
                        .ToListAsync(cancellationToken);

                    var roomResponses = _mapper.Map<List<RoomResponse>>(items);

                    foreach (var response in roomResponses)
                    {
                        var room = items.First(r => r.Id == response.Id);
                        response.CompanyID = room.Location.CompanyID;
                        response.OrganizationID = room.Location.Company.OrganizationID;
                        response.CompanyName = room.Location.Company.CompanyName;
                        response.OrganizationName = room.Location.Company.Organization.OrganizationName;
                    }

                    return BaseListResponse<RoomResponse>.SuccessResult(
                        data: roomResponses,
                        totalCount: totalCount,
                        pageSize: pageSize,
                        currentPage: pageIndex,
                        message: "Lấy danh sách phòng thành công"
                    );
                });

            return pagedResult;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi lấy danh sách phòng phân trang");
            return BaseListResponse<RoomResponse>.ErrorResult("Lỗi khi lấy danh sách phòng phân trang");
        }
    }

    public async Task<BaseListResponse<RoomResponse>> GetListRoom(int pageNumber, int pageSize, string sortBy,
        string sortDirection, string searchTerm, Guid companyId)
    {
        var roomRepository = _unitOfWork.GetRepositoryByEntity<Room>();
        var currentUserId = GetCurrentUserId();
        var isAdmin = await IsUserAdmin();

        var query = roomRepository.GetQueryable()
            .AsNoTracking();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            query = query.Where(r => r.Description.Contains(searchTerm) ||
                                     r.RoomNumber.Contains(searchTerm));
        }

        query = query.Include(r => r.Location)
            .ThenInclude(l => l.Company)
            .ThenInclude(c => c.Organization);

        // Lấy tổ chức của công ty
        var company = await _unitOfWork.GetRepositoryByEntity<Company>().GetQueryable()
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == companyId && !c.IsDeleted);

        if (company == null)
        {
            return BaseListResponse<RoomResponse>.ErrorResult("Không tìm thấy công ty");
        }

        var organizationId = company.OrganizationID;

        // Kiểm tra người dùng có thuộc tổ chức không (là owner hoặc member)
        var isOwner = await _unitOfWork.GetRepositoryByEntity<Organization>().GetQueryable()
            .AnyAsync(o => o.Id == organizationId && o.UserID == currentUserId && !o.IsDeleted);

        // Cho phép tất cả thành viên tổ chức đều xem được, bao gồm LocationManager và CompanyManager
        if (!isOwner && !isAdmin)
        {
            // Kiểm tra xem người dùng có phải là thành viên của tổ chức không
            var isMember = await _unitOfWork.GetRepositoryByEntity<OrganizationMember>().GetQueryable()
                .AnyAsync(m => m.OrganizationId == organizationId
                               && m.UserId == currentUserId
                               && m.IsActive
                               && !m.IsDeleted);

            if (!isMember)
            {
                return BaseListResponse<RoomResponse>.ErrorResult(
                    "Bạn không có quyền xem danh sách phòng của công ty này");
            }
        }

        // Lọc danh sách phòng theo công ty và không bị xóa
        query = query.Where(r => r.Location.CompanyID == companyId && !r.IsDeleted);

        if (!string.IsNullOrWhiteSpace(sortBy))
        {
            sortDirection = sortDirection?.ToLower() == "desc" ? "desc" : "asc";
            query = query.OrderBy($"{sortBy} {sortDirection}");
        }
        else
        {
            query = query.OrderByDescending(r => r.CreatedDate);
        }

        var totalCount = await query.CountAsync();
        query = query.Skip((pageNumber - 1) * pageSize)
            .Take(pageSize);

        var roomResponses = await query
            .ProjectTo<RoomResponse>(_mapper.ConfigurationProvider)
            .ToListAsync();

        return BaseListResponse<RoomResponse>.SuccessResult(
            roomResponses,
            totalCount,
            pageSize,
            pageNumber,
            "Lấy danh sách phòng thành công"
        );
    }

    public override async Task<BaseResponse<RoomResponse>> GetByIdAsync(Guid id)
    {
        try
        {
            await InvalidateCache(GetAllItemsCacheKey());
            var cacheKey = GetItemCacheKey(id);
            var response = await GetFromCacheOrDatabase<RoomResponse>(
                cacheKey,
                async () =>
                {
                    var room = await _repository.GetQueryable()
                        .AsNoTracking()
                        .Include(r => r.Location)
                        .ThenInclude(l => l.Company)
                        .ThenInclude(c => c.Organization)
                        .FirstOrDefaultAsync(r => r.Id == id && !r.IsDeleted);

                    if (room == null)
                        return null;

                    var currentUserId = GetCurrentUserId();

                    // Kiểm tra quyền truy cập (Admin, chủ sở hữu, CompanyManager hoặc LocationManager)
                    var hasAccess = await IsUserAdmin() ||
                                    room.Location.Company.Organization.UserID == currentUserId ||
                                    await HasViewPermission(room.Location.Id, room.Location.CompanyID);

                    if (!hasAccess)
                        return null;

                    return _mapper.Map<RoomResponse>(room);
                });

            if (response == null)
                return BaseResponse<RoomResponse>.ErrorResult("Không tìm thấy phòng hoặc bạn không có quyền truy cập");

            return BaseResponse<RoomResponse>.SuccessResult(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi trong GetByIdAsync cho Phòng có ID {Id}", id);
            return BaseResponse<RoomResponse>.ErrorResult(ex.Message);
        }
    }

    public override async Task<BaseResponse<RoomResponse>> CreateAsync(RoomRequest request)
    {
        try
        {
            var validationResult = await _validator.ValidateAsync(request);
            if (!validationResult.IsValid)
            {
                var errorMessages = string.Join(", ", validationResult.Errors.Select(e => e.ErrorMessage));
                return BaseResponse<RoomResponse>.ErrorResult($"Xác thực thất bại: {errorMessages}");
            }

            var currentUserId = GetCurrentUserId();

            // Lấy thông tin company để kiểm tra
            var company = await _unitOfWork.GetRepositoryByEntity<Company>().GetQueryable()
                .Include(c => c.Organization)
                .FirstOrDefaultAsync(c => c.Id == request.CompanyID && !c.IsDeleted);

            if (company == null)
            {
                return BaseResponse<RoomResponse>.ErrorResult("Không tìm thấy công ty");
            }

            // Kiểm tra quyền truy cập công ty
            var isAdmin = await IsUserAdmin();
            var isOwner = company.Organization.UserID == currentUserId;

            // Kiểm tra xem có phải là LocationManager không
            var isLocationManager = false;
            if (!isAdmin && !isOwner)
            {
                isLocationManager = await _unitOfWork.GetRepositoryByEntity<OrganizationMember>().GetQueryable()
                    .AnyAsync(m => m.OrganizationId == company.OrganizationID
                                   && m.UserId == currentUserId
                                   && m.IsActive
                                   && !m.IsDeleted
                                   && m.MemberRole == OrganizationMemberRole.LocationManager);

                if (!isLocationManager)
                {
                    return BaseResponse<RoomResponse>.ErrorResult("Bạn không có quyền tạo phòng trong công ty này");
                }
            }

            var locationRepository = _unitOfWork.GetRepositoryByEntity<Location>();
            var location = await locationRepository.GetQueryable()
                .AsNoTracking()
                .Include(l => l.Company)
                .ThenInclude(c => c.Organization)
                .FirstOrDefaultAsync(l => l.CompanyID == request.CompanyID && !l.IsDeleted);

            if (location == null)
                return BaseResponse<RoomResponse>.ErrorResult("Không tìm thấy địa điểm cho công ty được chỉ định");

            // Kiểm tra quyền thêm/sửa/xóa
            bool hasEditPermission = await HasEditPermission(location.Id, location.CompanyID);

            if (!hasEditPermission && location.Company.Organization.UserID != currentUserId && !await IsUserAdmin())
            {
                return BaseResponse<RoomResponse>.ErrorResult("Bạn không có quyền tạo phòng tại địa điểm này");
            }

            var isDuplicateRoomNumber = await IsDuplicateRoomNumber(request.RoomNumber, location.Id, Guid.Empty);
            if (isDuplicateRoomNumber)
            {
                return BaseResponse<RoomResponse>.ErrorResult("Số phòng đã tồn tại trong công ty này");
            }

            var entity = _mapper.Map<Room>(request);
            entity.LocationID = location.Id;
            entity.Code = GenerateCode(typeof(Room).Name.ToUpper());
            entity.CreatedDate = GetLocalTime();
            entity.IsDeleted = false;

            await _repository.AddAsync(entity);
            var result = await _unitOfWork.SaveChangesAsync();

            if (!result)
                return BaseResponse<RoomResponse>.ErrorResult($"Lỗi khi lưu phòng!");

            await InvalidateCache(GetAllItemsCacheKey());

            return BaseResponse<RoomResponse>.SuccessResult(null, "Tạo phòng thành công");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi trong CreateAsync cho Phòng");
            return BaseResponse<RoomResponse>.ErrorResult(ex.Message);
        }
    }

    public override async Task<BaseResponse<RoomResponse>> UpdateAsync(Guid id, RoomRequest request)
    {
        try
        {
            var validationResult = await _validator.ValidateAsync(request);
            if (!validationResult.IsValid)
            {
                var errorMessages = string.Join(", ", validationResult.Errors.Select(e => e.ErrorMessage));
                return BaseResponse<RoomResponse>.ErrorResult($"Xác thực thất bại: {errorMessages}");
            }

            var currentUserId = GetCurrentUserId();

            var existingRoom = await _repository.GetQueryable()
                .AsNoTracking()
                .Include(r => r.Location)
                .ThenInclude(l => l.Company)
                .ThenInclude(c => c.Organization)
                .FirstOrDefaultAsync(r => r.Id == id && !r.IsDeleted);

            if (existingRoom == null)
                return BaseResponse<RoomResponse>.ErrorResult("Không tìm thấy phòng");

            // Kiểm tra quyền sửa
            var isAdmin = await IsUserAdmin();
            var isOwner = existingRoom.Location.Company.Organization.UserID == currentUserId;

            // Kiểm tra xem có phải là LocationManager không
            var isLocationManager = false;
            if (!isAdmin && !isOwner)
            {
                isLocationManager = await _unitOfWork.GetRepositoryByEntity<OrganizationMember>().GetQueryable()
                    .AnyAsync(m => m.OrganizationId == existingRoom.Location.Company.OrganizationID
                                   && m.UserId == currentUserId
                                   && m.IsActive
                                   && !m.IsDeleted
                                   && m.MemberRole == OrganizationMemberRole.LocationManager);

                if (!isLocationManager)
                {
                    return BaseResponse<RoomResponse>.ErrorResult("Bạn không có quyền cập nhật phòng này");
                }
            }

            // Kiểm tra xem có quyền truy cập công ty đích không
            if (existingRoom.Location.CompanyID != request.CompanyID)
            {
                var targetCompany = await _unitOfWork.GetRepositoryByEntity<Company>().GetQueryable()
                    .Include(c => c.Organization)
                    .FirstOrDefaultAsync(c => c.Id == request.CompanyID && !c.IsDeleted);

                if (targetCompany == null)
                {
                    return BaseResponse<RoomResponse>.ErrorResult("Không tìm thấy công ty đích");
                }

                var canAccessTargetCompany = isAdmin || targetCompany.Organization.UserID == currentUserId;

                if (!canAccessTargetCompany && isLocationManager)
                {
                    // Kiểm tra xem LocationManager có quyền truy cập công ty đích không
                    canAccessTargetCompany = await _unitOfWork.GetRepositoryByEntity<OrganizationMember>()
                        .GetQueryable()
                        .AnyAsync(m => m.OrganizationId == targetCompany.OrganizationID
                                       && m.UserId == currentUserId
                                       && m.IsActive
                                       && !m.IsDeleted
                                       && m.MemberRole == OrganizationMemberRole.LocationManager);
                }

                if (!canAccessTargetCompany)
                {
                    return BaseResponse<RoomResponse>.ErrorResult(
                        "Bạn không có quyền chuyển phòng này sang công ty khác");
                }
            }

            var locationId = await _unitOfWork.GetRepositoryByEntity<Location>().GetQueryable()
                .Where(l => l.CompanyID == request.CompanyID && !l.IsDeleted)
                .Select(l => l.Id)
                .FirstOrDefaultAsync();

            if (locationId == Guid.Empty)
                return BaseResponse<RoomResponse>.ErrorResult("Không tìm thấy địa điểm cho công ty được chỉ định");

            if (existingRoom.RoomNumber != request.RoomNumber)
            {
                var isDuplicateRoomNumber = await IsDuplicateRoomNumber(request.RoomNumber, locationId, id);
                if (isDuplicateRoomNumber)
                {
                    return BaseResponse<RoomResponse>.ErrorResult("Số phòng đã tồn tại trong công ty này");
                }
            }

            var roomToUpdate = await _repository.GetById(id);
            _mapper.Map(request, roomToUpdate);
            roomToUpdate.LocationID = locationId;
            roomToUpdate.LastUpdatedDate = GetLocalTime();

            await _repository.UpdateAsync(roomToUpdate);
            var result = await _unitOfWork.SaveChangesAsync();

            if (!result)
                return BaseResponse<RoomResponse>.ErrorResult("Lỗi khi lưu phòng");

            await InvalidateCache(GetAllItemsCacheKey(), GetItemCacheKey(id));
            return BaseResponse<RoomResponse>.SuccessResult(null, "Cập nhật phòng thành công");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi trong UpdateAsync cho Phòng có ID {Id}", id);
            return BaseResponse<RoomResponse>.ErrorResult(ex.Message);
        }
    }

    public override async Task<BaseResponse<bool>> DeleteAsync(Guid id)
    {
        try
        {
            var room = await _repository.GetQueryable()
                .AsNoTracking()
                .Include(r => r.RoomGates)
                .ThenInclude(ga => ga.Gate)
                .Include(r => r.Location)
                .ThenInclude(l => l.Company)
                .ThenInclude(c => c.Organization)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (room == null)
                return BaseResponse<bool>.ErrorResult("Không tìm thấy phòng");

            var currentUserId = GetCurrentUserId();

            // Kiểm tra quyền xóa
            var isAdmin = await IsUserAdmin();
            var isOwner = room.Location.Company.Organization.UserID == currentUserId;

            // Kiểm tra xem có phải là LocationManager không
            var isLocationManager = false;
            if (!isAdmin && !isOwner)
            {
                isLocationManager = await _unitOfWork.GetRepositoryByEntity<OrganizationMember>().GetQueryable()
                    .AnyAsync(m => m.OrganizationId == room.Location.Company.OrganizationID
                                   && m.UserId == currentUserId
                                   && m.IsActive
                                   && !m.IsDeleted
                                   && m.MemberRole == OrganizationMemberRole.LocationManager);

                if (!isLocationManager)
                {
                    return BaseResponse<bool>.ErrorResult("Bạn không có quyền xóa phòng này");
                }
            }

            var activeGateAssignments = room.RoomGates
                .Where(ga =>
                    !ga.IsDeleted &&
                    ga.Gate != null &&
                    ga.Gate.Status == GateStatus.ACTIVE)
                .ToList();

            if (activeGateAssignments.Any())
            {
                return BaseResponse<bool>.ErrorResult(
                    "Không thể xóa phòng có cổng đang hoạt động. Vui lòng gỡ bỏ hoặc vô hiệu hóa cổng trước.");
            }

            var result = await base.DeleteAsync(id);

            if (result.Success)
            {
                await InvalidateAllRoomCache();
            }

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi trong DeleteAsync cho Phòng có ID {Id}", id);
            return BaseResponse<bool>.ErrorResult($"Lỗi khi xóa phòng: {ex.Message}");
        }
    }

    private Guid GetCurrentUserId()
    {
        return Guid.Parse(UserHelper.GetCurrentUserId(_httpContextAccessor.HttpContext));
    }

    private async Task<bool> UserHasAccessToCompany(Guid userId, Guid companyId)
    {
        var companyRepository = _unitOfWork.GetRepositoryByEntity<Company>();
        return await companyRepository.GetQueryable()
            .Include(c => c.Organization)
            .AnyAsync(c => c.Id == companyId &&
                           c.Organization.UserID == userId &&
                           !c.IsDeleted);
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

    private async Task<bool> IsDuplicateRoomNumber(string roomNumber, Guid locationId, Guid roomIdToExclude)
    {
        var query = _repository.GetQueryable()
            .Where(r => r.LocationID == locationId &&
                        r.RoomNumber == roomNumber &&
                        !r.IsDeleted);

        if (roomIdToExclude != Guid.Empty)
        {
            query = query.Where(r => r.Id != roomIdToExclude);
        }

        return await query.AnyAsync();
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
                .AnyAsync(m =>
                    m.OrganizationId == organizationId && m.UserId == currentUserId && m.IsActive && !m.IsDeleted);

            return isMember;
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>
    /// Kiểm tra người dùng có quyền xem phòng tại location (gồm Admin, Owner, LocationManager, CompanyManager và các member khác)
    /// Mọi thành viên của tổ chức đều có quyền xem
    /// </summary>
    public async Task<bool> HasViewPermission(Guid locationId, Guid companyId)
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

            // Kiểm tra người dùng có phải là thành viên của tổ chức không
            // Mọi thành viên đều có quyền xem (LocationManager, CompanyManager, và các vai trò khác)
            var isMember = await _unitOfWork.GetRepositoryByEntity<OrganizationMember>().GetQueryable()
                .AnyAsync(m => m.OrganizationId == organizationId
                               && m.UserId == currentUserId
                               && m.IsActive
                               && !m.IsDeleted);

            return isMember;
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>
    /// Kiểm tra người dùng có quyền chỉnh sửa/xóa phòng tại location (chỉ gồm Admin, Owner, LocationManager)
    /// CompanyManager KHÔNG có quyền sửa/xóa
    /// </summary>
    public async Task<bool> HasEditPermission(Guid locationId, Guid companyId)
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

            var location = await _unitOfWork.GetRepositoryByEntity<Location>().GetQueryable()
                .Include(l => l.Company)
                .FirstOrDefaultAsync(l => l.Id == locationId && !l.IsDeleted);

            if (location == null)
            {
                return false;
            }

            var organizationId = location.Company.OrganizationID;
            var isOwner = await _unitOfWork.GetRepositoryByEntity<Organization>().GetQueryable()
                .AnyAsync(o => o.Id == organizationId && o.UserID == currentUserId && !o.IsDeleted);

            if (isOwner)
            {
                return true;
            }

            var isLocationManager = await _unitOfWork.GetRepositoryByEntity<OrganizationMember>().GetQueryable()
                .AnyAsync(m => m.OrganizationId == organizationId
                               && m.UserId == currentUserId
                               && m.IsActive
                               && !m.IsDeleted
                               && m.MemberRole == OrganizationMemberRole.LocationManager);

            return isLocationManager;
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

            var isAdmin = await IsUserAdmin();
            if (isAdmin)
            {
                return true;
            }

            var company = await _unitOfWork.GetRepositoryByEntity<Company>().GetQueryable()
                .FirstOrDefaultAsync(c => c.Id == companyId && !c.IsDeleted);

            if (company == null)
            {
                return false;
            }

            var organizationId = company.OrganizationID;
            var isOwner = await _unitOfWork.GetRepositoryByEntity<Organization>().GetQueryable()
                .AnyAsync(o => o.Id == organizationId && o.UserID == currentUserId && !o.IsDeleted);

            if (isOwner)
            {
                return true;
            }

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

    private async Task InvalidateAllRoomCache()
    {
        try
        {
            await InvalidateCache(GetAllItemsCacheKey());
            await InvalidateAllPagedCache();

            _logger.LogInformation("Cache của cổng đã được xóa thành công");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi xóa cache của cổng");
        }
    }

    private async Task InvalidateAllPagedCache()
    {
        try
        {
            var keysToDelete = new List<string>();
            for (int i = 1; i <= 10; i++)
            {
                keysToDelete.Add(GetPagedCacheKey(i, 10, null, null, null));
            }

            foreach (var key in keysToDelete)
            {
                await _cache.RemoveAsync(key);
                _logger.LogInformation($"Đã xóa cache key: {key}");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi xóa cache phân trang");
        }
    }

    protected override Expression<Func<Room, bool>> BuildSearchTermFilter(string searchTerm)
    {
        if (string.IsNullOrWhiteSpace(searchTerm))
            return null;

        searchTerm = searchTerm.Trim().ToLower();
        return r => r.RoomNumber.ToLower().Contains(searchTerm) ||
                    r.Description.ToLower().Contains(searchTerm) ||
                    r.Floor.ToLower().Contains(searchTerm);
    }
}