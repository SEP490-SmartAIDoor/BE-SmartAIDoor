using System.Linq.Dynamic.Core;
using System.Linq.Expressions;
using AutoMapper;
using AutoMapper.QueryableExtensions;
using BusinessLogicLayer.Helpers;
using BusinessLogicLayer.Models.Requests;
using BusinessLogicLayer.ServiceContracts;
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

        query = query.Where(r => r.Location.CompanyID == companyId &&
                                 r.Location.Company.Organization.UserID == currentUserId &&
                                 !r.IsDeleted);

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
                    if (room.Location.Company.Organization.UserID != currentUserId)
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

            if (!await UserHasAccessToCompany(currentUserId, request.CompanyID))
            {
                return BaseResponse<RoomResponse>.ErrorResult("Bạn không có quyền tạo phòng trong công ty này");
            }

            var locationRepository = _unitOfWork.GetRepositoryByEntity<Location>();
            var location = await locationRepository.GetQueryable()
                .AsNoTracking()
                .Include(l => l.Company)
                .ThenInclude(c => c.Organization)
                .FirstOrDefaultAsync(l => l.CompanyID == request.CompanyID && !l.IsDeleted);

            if (location == null)
                return BaseResponse<RoomResponse>.ErrorResult("Không tìm thấy địa điểm cho công ty được chỉ định");

            if (location.Company.Organization.UserID != currentUserId)
            {
                return BaseResponse<RoomResponse>.ErrorResult("Địa điểm không thuộc tổ chức của bạn");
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

            if (existingRoom.Location.Company.Organization.UserID != currentUserId)
                return BaseResponse<RoomResponse>.ErrorResult("Bạn không có quyền cập nhật phòng này");

            if (!await UserHasAccessToCompany(currentUserId, request.CompanyID))
            {
                return BaseResponse<RoomResponse>.ErrorResult("Bạn không có quyền chuyển phòng này sang công ty khác");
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
            if (room.Location.Company.Organization.UserID != currentUserId)
            {
                return BaseResponse<bool>.ErrorResult("Bạn không có quyền xóa phòng này");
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

            var result = await _repository.DeleteAsync(id);

            if (!result)
                return BaseResponse<bool>.ErrorResult("Lỗi khi xóa phòng");

            await InvalidateCache(GetAllItemsCacheKey(), GetItemCacheKey(id));

            return BaseResponse<bool>.SuccessResult(true, "Xóa phòng thành công");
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