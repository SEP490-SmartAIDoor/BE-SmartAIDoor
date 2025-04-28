using System.Linq.Dynamic.Core;
using System.Linq.Expressions;
using System.Security.Claims;
using AutoMapper;
using AutoMapper.QueryableExtensions;
using BusinessLogicLayer.Helpers;
using BusinessLogicLayer.Models.Requests.GateRequest;
using BusinessLogicLayer.Models.Responses.DeviceResponse;
using BusinessLogicLayer.ServiceContracts;
using DataAccessLayer.Entities;
using DataAccessLayer.Enums;
using FluentValidation;
using FluentValidation.Results;
using Google.Apis.Requests;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.GateResponse;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.RepositoryContracts.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks.Interfaces;

namespace BusinessLogicLayer.Services;

public class GateService : BaseService<Gate, GateDetailResponse, CreateOrUpdateGateRequest>, IGateService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<BaseService<Gate, GateDetailResponse, CreateOrUpdateGateRequest>> _logger;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IValidator<CreateOrUpdateGateRequest> _createOrUpdateGateValidator;
    private readonly IValidator<AssignGateBatchRequest> _assignGateValidator;
    private readonly IValidator<UnassignGateFromRoomRequest> _unassignGateFromRoomValidator;
    private readonly IBaseRepository<Room> _roomRepository;
    private readonly IBaseRepository<Role> _roleRepository;
    private readonly IBaseRepository<RoomGate> _gateAssignmentRepository;
    private readonly IBaseRepository<Organization> _organizationRepository;
    private readonly IBaseRepository<OrganizationMember> _organizationMemberRepository;

    public GateService(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ILogger<BaseService<Gate, GateDetailResponse, CreateOrUpdateGateRequest>> logger,
        IHttpContextAccessor httpContextAccessor,
        IValidator<CreateOrUpdateGateRequest> createOrUpdateGateValidator,
        IValidator<AssignGateBatchRequest> assignGateValidator,
        IValidator<UnassignGateFromRoomRequest> unassignGateFromRoomValidator,
        IDistributedCache cache)
        : base(unitOfWork, mapper, logger, cache)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
        _httpContextAccessor = httpContextAccessor;
        _createOrUpdateGateValidator = createOrUpdateGateValidator;
        _unassignGateFromRoomValidator = unassignGateFromRoomValidator;
        _assignGateValidator = assignGateValidator;
        _roomRepository = _unitOfWork.GetRepositoryByEntity<Room>();
        _roleRepository = _unitOfWork.GetRepositoryByEntity<Role>();
        _gateAssignmentRepository = _unitOfWork.GetRepositoryByEntity<RoomGate>();
        _organizationRepository = _unitOfWork.GetRepositoryByEntity<Organization>();
        _organizationMemberRepository = _unitOfWork.GetRepositoryByEntity<OrganizationMember>();
    }

    public async Task<BaseResponse<List<GateRoomAssignmentResponse>>> GetAllAssignedGatesWithRoomDetailsAsync(
        string searchTerm = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (!IsUserCustomer())
            {
                return BaseResponse<List<GateRoomAssignmentResponse>>.ErrorResult(
                    "Chỉ khách hàng (CUSTOMER) mới có thể xem danh sách cổng đã phân công");
            }

            var currentUserId = GetCurrentUserId();

            var query = _gateAssignmentRepository.GetQueryable()
                .Where(rg => !rg.IsDeleted &&
                             rg.Room.Location.Company.Organization.UserID == currentUserId);

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                searchTerm = searchTerm.Trim().ToLower();
                query = query.Where(rg =>
                    rg.Gate.GateName.ToLower().Contains(searchTerm) ||
                    rg.Room.RoomNumber.ToLower().Contains(searchTerm) ||
                    rg.Room.Location.Address.ToLower().Contains(searchTerm) ||
                    rg.Room.Location.Company.CompanyName.ToLower().Contains(searchTerm));
            }

            var assignments = await query
                .Select(rg => new GateRoomAssignmentResponse
                {
                    AssignmentId = rg.Id,
                    GateId = rg.GateID,
                    GateName = rg.Gate.GateName,
                    GateModel = rg.Gate.Model,
                    GateStatus = rg.Gate.Status,

                    RoomId = rg.RoomID,
                    RoomNumber = rg.Room.RoomNumber,
                    Floor = rg.Room.Floor,
                    RoomDescription = rg.Room.Description,
                    RoomType = rg.Room.RoomType,

                    LocationId = rg.Room.LocationID,
                    LocationAddress = rg.Room.Location.Address,
                    City = rg.Room.Location.City,
                    District = rg.Room.Location.District,

                    CompanyId = rg.Room.Location.CompanyID,
                    CompanyName = rg.Room.Location.Company.CompanyName,
                    OrganizationId = rg.Room.Location.Company.OrganizationID,
                    OrganizationName = rg.Room.Location.Company.Organization.OrganizationName
                })
                .ToListAsync(cancellationToken);

            if (!assignments.Any())
            {
                return BaseResponse<List<GateRoomAssignmentResponse>>.SuccessResult(
                    new List<GateRoomAssignmentResponse>(),
                    "Không có cổng nào được phân công"
                );
            }

            return BaseResponse<List<GateRoomAssignmentResponse>>.SuccessResult(
                assignments,
                $"Đã tìm thấy {assignments.Count} cổng đã được phân công"
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi lấy danh sách cổng đã phân công");
            return BaseResponse<List<GateRoomAssignmentResponse>>.ErrorResult(
                "Lỗi khi lấy danh sách cổng đã phân công");
        }
    }

    public async Task<BaseListResponse<GateDetailResponse>> GetGatesByRoom(Guid roomId, int pageNumber, int pageSize,
        string sortBy, string sortDirection, string searchTerm)
    {
        var gateRepository = _unitOfWork.GetRepositoryByEntity<Gate>();
        var currentUserId = GetCurrentUserId();
        var query = gateRepository.GetQueryable()
            .AsNoTracking();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            query = query.Where(g => g.GateName.Contains(searchTerm)
                                     || g.Model.Contains(searchTerm));
        }

        query = query.AsSplitQuery().Include(g => g.RoomGates)
            .ThenInclude(ga => ga.Room)
            .ThenInclude(r => r.Location)
            .ThenInclude(l => l.Company)
            .ThenInclude(c => c.Organization);

        query = query.Where(g => g.RoomGates.Any(ga => ga.RoomID == roomId
                                                       && ga.Room.Location.Company.Organization.UserID ==
                                                       currentUserId)
                                 && !g.IsDeleted);

        if (!string.IsNullOrWhiteSpace(sortBy))
        {
            sortDirection = sortDirection?.ToLower() == "desc" ? "desc" : "asc";
            query = query.OrderBy($"{sortBy} {sortDirection}");
        }
        else
        {
            query = query.OrderByDescending(g => g.CreatedDate);
        }

        var totalCount = await query.CountAsync();
        query = query.Skip((pageNumber - 1) * pageSize)
            .Take(pageSize);
        var gateResponses = await query
            .ProjectTo<GateDetailResponse>(_mapper.ConfigurationProvider)
            .ToListAsync();

        return BaseListResponse<GateDetailResponse>.SuccessResult(
            gateResponses,
            totalCount,
            pageSize,
            pageNumber,
            "Get gates successfully"
        );
    }

    public override async Task<BaseResponse<GateDetailResponse>> GetByIdAsync(Guid id)
    {
        try
        {
            await InvalidateCache(GetAllItemsCacheKey());
            var cacheKey = GetItemCacheKey(id);
            var currentUserId = GetCurrentUserId();
            var userPersonName = await GetUserPersonName(currentUserId.ToString());

            var gate = await GetFromCacheOrDatabase<GateDetailResponse>(
                cacheKey,
                async () =>
                {
                    var gateFromDb = await _repository.GetQueryable()
                        .Where(g => g.Id == id && !g.IsDeleted &&
                                    (g.CreatedBy == userPersonName ||
                                     g.RoomGates.Any(ga =>
                                         !ga.IsDeleted &&
                                         !ga.Room.IsDeleted &&
                                         ga.Room.Location.Company.Organization.UserID == currentUserId)))
                        .Select(g => new GateDetailResponse(
                            g.Id,
                            g.GateName,
                            g.Status,
                            g.Model,
                            g.Description,
                            g.Code,
                            g.CreatedDate,
                            g.RoomGates.FirstOrDefault(ga => !ga.IsDeleted).Room.Location.Company.Id,
                            g.RoomGates.FirstOrDefault(ga => !ga.IsDeleted).Room.Location.Company.CompanyName,
                            g.RoomGates.FirstOrDefault(ga => !ga.IsDeleted).Room.Location.Company.Organization.Id,
                            g.RoomGates.FirstOrDefault(ga => !ga.IsDeleted).Room.Location.Company.Organization
                                .OrganizationName,
                            g.RoomGates
                                .Where(ga => !ga.IsDeleted && !ga.Room.IsDeleted)
                                .Select(ga => new GateAssignmentResponse(
                                    ga.Room.Id,
                                    ga.Room.RoomNumber,
                                    ga.Room.Floor,
                                    ga.Room.Location.Address,
                                    ga.Room.Location.Company.CompanyName,
                                    ga.Room.Location.Company.Organization.OrganizationName
                                )).ToList(),
                            g.GateDevices
                                .Where(gd => !gd.IsDeleted)
                                .Select(gd => new DeviceAssignmentResponse(
                                    gd.Device.Id,
                                    gd.Device.DeviceName,
                                    gd.Device.Model,
                                    gd.Device.Company.Location.Rooms.FirstOrDefault().RoomNumber,
                                    gd.Device.Company.Location.Rooms.FirstOrDefault().Floor,
                                    gd.Device.CompanyID,
                                    gd.Device.Company.CompanyName,
                                    gd.Device.Company.OrganizationID,
                                    gd.Device.Company.Organization.OrganizationName,
                                    gd.StartDate,
                                    gd.EndDate,
                                    gd.Gate.RoomGates.Where(rg => !rg.IsDeleted).Select(rg => rg.RoomID)
                                        .FirstOrDefault()
                                )).ToList()
                        ))
                        .SingleOrDefaultAsync();

                    return gateFromDb;
                });

            if (gate == null)
                return BaseResponse<GateDetailResponse>.ErrorResult("Không tìm thấy cổng hoặc không có quyền truy cập");

            return BaseResponse<GateDetailResponse>.SuccessResult(gate);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi lấy thông tin cổng với ID {Id}", id);
            return BaseResponse<GateDetailResponse>.ErrorResult("Lỗi khi lấy thông tin cổng");
        }
    }

    public override async Task<BaseListResponse<GateDetailResponse>> GetPagedListAsync(
        Expression<Func<Gate, bool>> filter = null,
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

            var pagedResult = await GetFromCacheOrDatabase<BaseListResponse<GateDetailResponse>>(
                cacheKey,
                async () =>
                {
                    var query = _repository.GetQueryable()
                        .Where(g => !g.IsDeleted);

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

                    if (IsUserCustomer())
                    {
                        var currentUserId = GetCurrentUserId();
                        var userPersonName = await GetUserPersonName(currentUserId.ToString());

                        query = query.Where(g =>
                            g.CreatedBy == userPersonName ||
                            g.RoomGates.Any(ga =>
                                ga.Room.Location.Company.Organization.UserID == currentUserId));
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
                        query = query.OrderByDescending(g => g.CreatedDate);
                    }

                    var gates = await query
                        .Skip((pageIndex - 1) * pageSize)
                        .Take(pageSize)
                        .Select(g => new GateDetailResponse(
                            g.Id,
                            g.GateName,
                            g.Status,
                            g.Model,
                            g.Description,
                            g.Code,
                            g.CreatedDate,
                            g.RoomGates.FirstOrDefault(ga => !ga.IsDeleted).Room.Location.CompanyID,
                            g.RoomGates.FirstOrDefault(ga => !ga.IsDeleted).Room.Location.Company.CompanyName,
                            g.RoomGates.FirstOrDefault(ga => !ga.IsDeleted).Room.Location.Company.OrganizationID,
                            g.RoomGates.FirstOrDefault(ga => !ga.IsDeleted).Room.Location.Company.Organization
                                .OrganizationName,
                            g.RoomGates
                                .Where(ga => !ga.IsDeleted)
                                .Select(ga => new GateAssignmentResponse(
                                    ga.Room.Id,
                                    ga.Room.RoomNumber,
                                    ga.Room.Floor,
                                    ga.Room.Location.Address,
                                    ga.Room.Location.Company.CompanyName,
                                    ga.Room.Location.Company.Organization.OrganizationName
                                )).ToList(),
                            g.GateDevices
                                .Where(gd => !gd.IsDeleted)
                                .Select(gd => new DeviceAssignmentResponse(
                                    gd.Device.Id,
                                    gd.Device.DeviceName,
                                    gd.Device.Model,
                                    gd.Device.Company.Location.Rooms.FirstOrDefault().RoomNumber,
                                    gd.Device.Company.Location.Rooms.FirstOrDefault().Floor,
                                    gd.Device.CompanyID,
                                    gd.Device.Company.CompanyName,
                                    gd.Device.Company.OrganizationID,
                                    gd.Device.Company.Organization.OrganizationName,
                                    gd.StartDate,
                                    gd.EndDate,
                                    gd.Gate.RoomGates.Where(rg => !rg.IsDeleted).Select(rg => rg.RoomID)
                                        .FirstOrDefault()
                                )).ToList()
                        ))
                        .ToListAsync(cancellationToken);

                    return BaseListResponse<GateDetailResponse>.SuccessResult(
                        data: gates,
                        totalCount: totalCount,
                        pageSize: pageSize,
                        currentPage: pageIndex
                    );
                });

            return pagedResult;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi lấy danh sách cổng phân trang");
            return BaseListResponse<GateDetailResponse>.ErrorResult("Lỗi khi lấy danh sách cổng phân trang");
        }
    }

    public override async Task<BaseResponse<GateDetailResponse>> CreateAsync(CreateOrUpdateGateRequest request)
    {
        try
        {
            if (request == null)
                throw new ArgumentNullException(nameof(request));

            ValidationResult createOrUpdateGateRequestValidationResult =
                await _createOrUpdateGateValidator.ValidateAsync(request);
            if (!createOrUpdateGateRequestValidationResult.IsValid)
            {
                string errors = string.Join(", ",
                    createOrUpdateGateRequestValidationResult.Errors.Select(e => e.ErrorMessage));
                throw new ArgumentException(errors);
            }

            var currentUserId = GetCurrentUserId();
            var userPersonName = await GetUserPersonName(currentUserId.ToString());

            var isUserCustomer = IsUserCustomer();
            var isAdmin = await IsUserAdmin();

            var hasPermission = isUserCustomer || isAdmin;

            // For LocationManager, we need to check their specific permissions
            if (!hasPermission)
            {
                var isLocationManager = await _organizationMemberRepository.GetQueryable()
                    .AnyAsync(m => m.UserId == currentUserId
                                   && m.IsActive
                                   && !m.IsDeleted
                                   && m.MemberRole == OrganizationMemberRole.LocationManager);

                hasPermission = isLocationManager;
            }

            if (!hasPermission)
            {
                return BaseResponse<GateDetailResponse>.ErrorResult(
                    "Bạn không có quyền tạo cổng. Chỉ khách hàng (CUSTOMER), admin hoặc quản lý địa điểm (LocationManager) mới có thể tạo cổng");
            }

            if (await _repository.GetQueryable()
                    .AnyAsync(g => g.GateName == request.GateName && !g.IsDeleted &&
                                   g.CreatedBy == userPersonName))
            {
                return BaseResponse<GateDetailResponse>.ErrorResult(
                    $"Cổng có tên {request.GateName} đã tồn tại");
            }

            var now = GetLocalTime();
            var today = now.Date;
            var tomorrow = today.AddDays(1);
            var currentCount = await _repository.GetQueryable()
                .CountAsync(d => d.CreatedDate >= today && d.CreatedDate < tomorrow && !d.IsDeleted);

            var gate = _mapper.Map<Gate>(request);
            gate.Code = GenerateGateCode(typeof(Gate).Name.ToUpper(), currentCount + 1);
            gate.CreatedDate = GetLocalTime();
            gate.CreatedBy = userPersonName;

            await _repository.AddAsync(gate);
            var result = await _unitOfWork.SaveChangesAsync();
            if (!result)
                return BaseResponse<GateDetailResponse>.ErrorResult("Lỗi khi lưu cổng");

            await InvalidateAllGateCache();

            return BaseResponse<GateDetailResponse>.SuccessResult(
                null,
                $"Cổng {gate.GateName} đã được tạo thành công"
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi tạo cổng");
            return BaseResponse<GateDetailResponse>.ErrorResult("Lỗi khi tạo cổng");
        }
    }

    public override async Task<BaseResponse<GateDetailResponse>> UpdateAsync(
        Guid id,
        CreateOrUpdateGateRequest request)
    {
        try
        {
            if (request == null)
                throw new ArgumentNullException(nameof(request));

            ValidationResult createOrUpdateGateRequestValidationResult =
                await _createOrUpdateGateValidator.ValidateAsync(request);
            if (!createOrUpdateGateRequestValidationResult.IsValid)
            {
                string errors = string.Join(", ",
                    createOrUpdateGateRequestValidationResult.Errors.Select(e => e.ErrorMessage));
                throw new ArgumentException(errors);
            }

            var currentUserId = GetCurrentUserId();
            var userPersonName = await GetUserPersonName(currentUserId.ToString());
            var gate = await _repository.GetQueryable()
                .Include(g => g.RoomGates)
                .ThenInclude(ga => ga.Room)
                .ThenInclude(r => r.Location)
                .ThenInclude(l => l.Company)
                .Include(g => g.GateDevices)
                .FirstOrDefaultAsync(g => g.Id == id && !g.IsDeleted);

            if (gate == null)
                return BaseResponse<GateDetailResponse>.ErrorResult("Không tìm thấy cổng");

            if (gate.RoomGates.Any(rg => !rg.IsDeleted))
            {
                return BaseResponse<GateDetailResponse>.ErrorResult(
                    "Không thể cập nhật cổng vì cổng đã được gắn vào phòng. Vui lòng gỡ bỏ phân công trước khi cập nhật.");
            }

            // Check permissions
            var isUserCustomer = IsUserCustomer();
            var isAdmin = await IsUserAdmin();
            var isOwner = gate.RoomGates.Any(ga => !ga.IsDeleted &&
                                                   ga.Room.Location.Company.Organization.UserID == currentUserId);
            var createdByUser = gate.CreatedBy == userPersonName;

            var hasPermission = isUserCustomer || isAdmin || isOwner || createdByUser;

            // Check if user is a LocationManager for this organization
            if (!hasPermission && gate.RoomGates.Any(ga => !ga.IsDeleted))
            {
                // Load the complete room data if it's not already loaded
                var roomGate = gate.RoomGates.FirstOrDefault(ga => !ga.IsDeleted);
                if (roomGate?.Room?.Location?.Company == null)
                {
                    // Load the necessary data
                    var roomId = roomGate?.RoomID ?? Guid.Empty;
                    if (roomId != Guid.Empty)
                    {
                        var room = await _roomRepository.GetQueryable()
                            .Include(r => r.Location)
                            .ThenInclude(l => l.Company)
                            .FirstOrDefaultAsync(r => r.Id == roomId && !r.IsDeleted);

                        if (room != null)
                        {
                            hasPermission = await HasEditPermission(room.LocationID, room.Location.CompanyID);
                        }
                    }
                }
                else
                {
                    // Use the already loaded data
                    var locationId = roomGate.Room.LocationID;
                    var companyId = roomGate.Room.Location.CompanyID;

                    hasPermission = await HasEditPermission(locationId, companyId);
                }
            }

            if (!hasPermission)
            {
                return BaseResponse<GateDetailResponse>.ErrorResult(
                    "Bạn không có quyền cập nhật cổng này. Chỉ khách hàng (CUSTOMER), admin, chủ sở hữu hoặc quản lý địa điểm (LocationManager) mới có thể cập nhật cổng");
            }

            if (gate.GateName != request.GateName &&
                await _repository.GetQueryable()
                    .AnyAsync(g => g.GateName == request.GateName && !g.IsDeleted &&
                                   g.CreatedBy == userPersonName))
            {
                return BaseResponse<GateDetailResponse>.ErrorResult(
                    $"Cổng có tên {request.GateName} đã tồn tại");
            }

            _mapper.Map(request, gate);

            if (request.GateStatus.HasValue)
            {
                if (request.GateStatus == GateStatus.INACTIVE)
                {
                    bool hasDevices = gate.GateDevices != null && gate.GateDevices.Any(gd => !gd.IsDeleted);
                    bool hasRooms = gate.RoomGates != null && gate.RoomGates.Any(rg => !rg.IsDeleted);

                    if (hasDevices || hasRooms)
                    {
                        return BaseResponse<GateDetailResponse>.ErrorResult(
                            "Không thể đặt cổng ở trạng thái không hoạt động khi đã có thiết bị hoặc phòng được phân công");
                    }
                }

                if (request.GateStatus == GateStatus.MAINTENANCE)
                {
                    bool hasDevices = gate.GateDevices != null && gate.GateDevices.Any(gd => !gd.IsDeleted);
                    bool hasRooms = gate.RoomGates != null && gate.RoomGates.Any(rg => !rg.IsDeleted);

                    if (hasDevices || hasRooms)
                    {
                        return BaseResponse<GateDetailResponse>.ErrorResult(
                            "Không thể đặt cổng ở trạng thái bảo trì khi đã có thiết bị hoặc phòng được phân công");
                    }
                }

                gate.Status = request.GateStatus.Value;
            }

            gate.LastUpdatedDate = GetLocalTime();
            gate.LastUpdatedBy = userPersonName;

            await _repository.UpdateAsync(gate);
            var result = await _unitOfWork.SaveChangesAsync();
            if (!result)
                return BaseResponse<GateDetailResponse>.ErrorResult("Lỗi khi cập nhật cổng");

            await InvalidateAllGateCache();

            return BaseResponse<GateDetailResponse>.SuccessResult(
                null,
                "Cập nhật cổng thành công"
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi cập nhật cổng với ID {Id}", id);
            return BaseResponse<GateDetailResponse>.ErrorResult("Lỗi khi cập nhật cổng");
        }
    }

    public async Task<BaseResponse<GateDetailResponse>> AssignBatchToRoomAsync(
        Guid id,
        List<AssignGateBatchRequest> batchRequest)
    {
        try
        {
            if (!IsUserCustomer())
            {
                return BaseResponse<GateDetailResponse>.ErrorResult(
                    "Chỉ khách hàng (CUSTOMER) mới có thể phân công cổng");
            }

            if (batchRequest == null || !batchRequest.Any())
                throw new ArgumentNullException(nameof(batchRequest), "Danh sách phân công không được để trống");

            if (batchRequest.Count > 1 || batchRequest.Select(r => r.RoomID).Distinct().Count() > 1)
                return BaseResponse<GateDetailResponse>.ErrorResult("Chỉ được chọn một phòng cho mỗi lần phân công");

            var allErrors = new List<string>();

            foreach (var singleRequest in batchRequest)
            {
                ValidationResult validationResult = await _assignGateValidator.ValidateAsync(singleRequest);

                if (!validationResult.IsValid)
                {
                    var errors = validationResult.Errors.Select(e => e.ErrorMessage);
                    allErrors.AddRange(errors);
                }
            }

            if (allErrors.Any())
            {
                return BaseResponse<GateDetailResponse>.ErrorResult(
                    $"{string.Join("; ", allErrors)}"
                );
            }

            var currentUserId = GetCurrentUserId();
            var userPersonName = await GetUserPersonName(currentUserId.ToString());
            var gate = await _repository.GetQueryable()
                .Include(g => g.RoomGates.Where(rg => !rg.IsDeleted))
                .FirstOrDefaultAsync(g => g.Id == id && !g.IsDeleted &&
                                          (g.CreatedBy == userPersonName ||
                                           g.RoomGates.Any(ga =>
                                               ga.Room.Location.Company.Organization.UserID == currentUserId)));

            if (gate == null)
                return BaseResponse<GateDetailResponse>.ErrorResult("Không tìm thấy cổng hoặc không có quyền truy cập");

            var isUserCustomer = IsUserCustomer();
            var isAdmin = await IsUserAdmin();
            var isOwner = gate.RoomGates.Any(ga => !ga.IsDeleted &&
                                                   ga.Room.Location.Company.Organization.UserID == currentUserId);
            var createdByUser = gate.CreatedBy == userPersonName;

            var hasPermission = isUserCustomer || isAdmin || isOwner || createdByUser;

            // For LocationManager, check their specific permissions
            if (!hasPermission)
            {
                var roomIdCheck = batchRequest.First().RoomID;
                var roomCheck = await _roomRepository.GetQueryable()
                    .Include(r => r.Location)
                    .ThenInclude(l => l.Company)
                    .FirstOrDefaultAsync(r => r.Id == roomIdCheck && !r.IsDeleted);

                if (roomCheck != null)
                {
                    hasPermission = await HasEditPermission(roomCheck.LocationID, roomCheck.Location.CompanyID);
                }
            }

            if (!hasPermission)
            {
                return BaseResponse<GateDetailResponse>.ErrorResult(
                    "Bạn không có quyền phân công cổng này. Chỉ khách hàng (CUSTOMER), admin, chủ sở hữu hoặc quản lý địa điểm (LocationManager) mới có thể phân công cổng");
            }

            if (gate.Status != GateStatus.ACTIVE)
                return BaseResponse<GateDetailResponse>.ErrorResult(
                    $"Cổng {gate.GateName} không ở trạng thái kích hoạt và không thể cài đặt");

            if (gate.RoomGates.Any())
                return BaseResponse<GateDetailResponse>.ErrorResult(
                    $"Cổng {gate.GateName} đã được phân công cho phòng khác. Vui lòng gỡ bỏ phân công hiện tại trước khi phân công cho phòng mới");

            var roomId = batchRequest.First().RoomID;

            var rooms = await _roomRepository.GetQueryable()
                .Where(r => r.Id == roomId && !r.IsDeleted &&
                            r.Location.Company.Organization.UserID == currentUserId)
                .Select(r => new
                {
                    Room = r,
                    LocationInfo = new
                    {
                        Location = r.Location,
                        Company = r.Location.Company,
                        Organization = r.Location.Company.Organization
                    },
                    RoomGates = r.RoomGates.Where(ga => !ga.IsDeleted)
                })
                .ToListAsync();

            if (!rooms.Any())
                return BaseResponse<GateDetailResponse>.ErrorResult(
                    "Phòng không tồn tại hoặc không có quyền truy cập");

            var room = rooms.First().Room;
            if (rooms.First().LocationInfo?.Company == null)
                return BaseResponse<GateDetailResponse>.ErrorResult(
                    $"Phòng {room.RoomNumber} phải thuộc một vị trí hợp lệ của công ty");

            var now = GetLocalTime();
            var newAssignment = new RoomGate
            {
                GateID = gate.Id,
                RoomID = roomId,
                InstalledBy = userPersonName,
                CreatedDate = now,
                CreatedBy = userPersonName,
            };

            await _gateAssignmentRepository.AddAsync(newAssignment);
            gate.RoomGates.Add(newAssignment);

            gate.LastUpdatedDate = now;
            gate.LastUpdatedBy = userPersonName;

            await _repository.UpdateAsync(gate);
            var result = await _unitOfWork.SaveChangesAsync();
            if (!result)
                return BaseResponse<GateDetailResponse>.ErrorResult("Lỗi khi phân công cổng");

            await InvalidateCache(GetAllItemsCacheKey(), GetItemCacheKey(id));

            return BaseResponse<GateDetailResponse>.SuccessResult(
                null,
                $"Phân công cổng thành công cho phòng {room.RoomNumber}"
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi phân công cổng cho Gate với ID {Id}", id);
            return BaseResponse<GateDetailResponse>.ErrorResult("Lỗi khi phân công cổng cho phòng");
        }
    }

    public async Task<BaseResponse<UnassignGateFromRoomResponse>> UnassignGateFromRoomAsync(
        UnassignGateFromRoomRequest request)
    {
        try
        {
            if (!IsUserCustomer())
            {
                return BaseResponse<UnassignGateFromRoomResponse>.ErrorResult(
                    "Chỉ khách hàng (CUSTOMER) mới có thể gỡ bỏ cổng khỏi phòng");
            }

            if (request == null)
                throw new ArgumentNullException(nameof(request));

            ValidationResult validationResult = await _unassignGateFromRoomValidator.ValidateAsync(request);
            if (!validationResult.IsValid)
            {
                string errors = string.Join(", ", validationResult.Errors.Select(e => e.ErrorMessage));
                throw new ArgumentException(errors);
            }

            var currentUserId = GetCurrentUserId();
            var userPersonName = await GetUserPersonName(currentUserId.ToString());

            var roomGateAssignment = await _gateAssignmentRepository.GetQueryable()
                .Include(rg => rg.Gate)
                .Include(rg => rg.Room)
                .ThenInclude(r => r.Location.Company.Organization)
                .FirstOrDefaultAsync(rg =>
                    rg.GateID == request.GateId &&
                    rg.RoomID == request.RoomId &&
                    !rg.IsDeleted &&
                    rg.Room.Location.Company.Organization.UserID == currentUserId);

            if (roomGateAssignment == null)
            {
                return BaseResponse<UnassignGateFromRoomResponse>.ErrorResult(
                    "Không tìm thấy phân công cổng cho phòng này hoặc không có quyền truy cập");
            }

            // Check permissions
            var isUserCustomer = IsUserCustomer();
            var isAdmin = await IsUserAdmin();
            var isOwner = roomGateAssignment.Room.Location.Company.Organization.UserID == currentUserId;
            var createdByUser = roomGateAssignment.CreatedBy == userPersonName;

            var hasPermission = isUserCustomer || isAdmin || isOwner || createdByUser;

            // Check if user is a LocationManager with permission for this room
            if (!hasPermission)
            {
                hasPermission = await HasEditPermission(
                    roomGateAssignment.Room.LocationID,
                    roomGateAssignment.Room.Location.CompanyID);
            }

            if (!hasPermission)
            {
                return BaseResponse<UnassignGateFromRoomResponse>.ErrorResult(
                    "Bạn không có quyền gỡ bỏ cổng khỏi phòng này. Chỉ khách hàng (CUSTOMER), admin, chủ sở hữu hoặc quản lý địa điểm (LocationManager) mới có thể thực hiện");
            }

            var gate = roomGateAssignment.Gate;
            var room = roomGateAssignment.Room;

            var hasAssignedDevices = await _unitOfWork.GetRepositoryByEntity<GateDevice>().GetQueryable()
                .AnyAsync(gd => gd.GateID == request.GateId && !gd.IsDeleted);

            if (hasAssignedDevices)
            {
                return BaseResponse<UnassignGateFromRoomResponse>.ErrorResult(
                    "Cổng này đang có thiết bị được gán. Vui lòng gỡ bỏ thiết bị trước khi gỡ bỏ cổng khỏi phòng.");
            }

            var now = GetLocalTime();

            await _unitOfWork.ExecuteInTransactionAsync(async () =>
            {
                roomGateAssignment.IsDeleted = true;
                roomGateAssignment.LastUpdatedDate = now;
                roomGateAssignment.LastUpdatedBy = userPersonName;
                await _gateAssignmentRepository.UpdateAsync(roomGateAssignment);

                gate.LastUpdatedDate = now;
                gate.LastUpdatedBy = userPersonName;
                await _repository.UpdateAsync(gate);

                await _unitOfWork.SaveChangesAsync();
            });

            await InvalidateCache(GetAllItemsCacheKey(), GetItemCacheKey(request.GateId));

            return BaseResponse<UnassignGateFromRoomResponse>.SuccessResult(
                null,
                $"Đã gỡ bỏ cổng khỏi phòng {room.RoomNumber} thành công"
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi gỡ bỏ cổng {GateId} khỏi phòng {RoomId}",
                request.GateId, request.RoomId);
            return BaseResponse<UnassignGateFromRoomResponse>.ErrorResult(
                "Lỗi khi gỡ bỏ cổng khỏi phòng: " + ex.Message);
        }
    }

    public override async Task<BaseResponse<bool>> DeleteAsync(Guid id)
    {
        try
        {
            var currentUserId = GetCurrentUserId();
            var userPersonName = await GetUserPersonName(currentUserId.ToString());
            var gate = await _repository.GetQueryable()
                .Include(g => g.RoomGates)
                .ThenInclude(ga => ga.Room)
                .ThenInclude(r => r.Location)
                .ThenInclude(l => l.Company)
                .FirstOrDefaultAsync(g => g.Id == id && !g.IsDeleted);

            if (gate == null)
                return BaseResponse<bool>.ErrorResult("Không tìm thấy cổng");

            // Check permissions
            var isUserCustomer = IsUserCustomer();
            var isAdmin = await IsUserAdmin();
            var isOwner = gate.RoomGates.Any(ga => !ga.IsDeleted &&
                                                   ga.Room.Location.Company.Organization.UserID == currentUserId);
            var createdByUser = gate.CreatedBy == userPersonName;

            var hasPermission = isUserCustomer || isAdmin || isOwner || createdByUser;

            // Check if user is a LocationManager for this organization
            if (!hasPermission && gate.RoomGates.Any(ga => !ga.IsDeleted))
            {
                // Load the complete room data if it's not already loaded
                var roomGate = gate.RoomGates.FirstOrDefault(ga => !ga.IsDeleted);
                if (roomGate?.Room?.Location?.Company == null)
                {
                    // Load the necessary data
                    var roomId = roomGate?.RoomID ?? Guid.Empty;
                    if (roomId != Guid.Empty)
                    {
                        var room = await _roomRepository.GetQueryable()
                            .Include(r => r.Location)
                            .ThenInclude(l => l.Company)
                            .FirstOrDefaultAsync(r => r.Id == roomId && !r.IsDeleted);

                        if (room != null)
                        {
                            hasPermission = await HasEditPermission(room.LocationID, room.Location.CompanyID);
                        }
                    }
                }
                else
                {
                    // Use the already loaded data
                    var locationId = roomGate.Room.LocationID;
                    var companyId = roomGate.Room.Location.CompanyID;

                    hasPermission = await HasEditPermission(locationId, companyId);
                }
            }

            if (!hasPermission)
            {
                return BaseResponse<bool>.ErrorResult(
                    "Bạn không có quyền xóa cổng này. Chỉ khách hàng (CUSTOMER), admin, chủ sở hữu hoặc quản lý địa điểm (LocationManager) mới có thể xóa cổng");
            }

            if (gate.RoomGates.Any(rg => !rg.IsDeleted))
                return BaseResponse<bool>.ErrorResult("Không thể xóa cổng có đơn vị đã được phân công");

            // Now proceed with base delete operation
            gate.IsDeleted = true;
            gate.LastUpdatedDate = GetLocalTime();
            gate.LastUpdatedBy = userPersonName;

            await _repository.UpdateAsync(gate);
            var result = await _unitOfWork.SaveChangesAsync();

            if (result)
            {
                await InvalidateAllGateCache();
                return BaseResponse<bool>.SuccessResult(true, "Xóa cổng thành công");
            }
            else
            {
                return BaseResponse<bool>.ErrorResult("Lỗi khi xóa cổng");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi xóa cổng với ID {Id}", id);
            return BaseResponse<bool>.ErrorResult("Lỗi khi xóa cổng");
        }
    }

    #region Helper Method

    private ClaimsPrincipal GetAuthenticatedUser()
    {
        var user = _httpContextAccessor.HttpContext?.User;
        if (user == null || !user.Identity.IsAuthenticated)
        {
            _logger.LogWarning("Người dùng là null hoặc chưa xác thực");
            throw new UnauthorizedAccessException("Người dùng chưa xác thực");
        }

        return user;
    }

    private bool IsUserCustomer()
    {
        try
        {
            var user = GetAuthenticatedUser();
            return user.IsInRole("CUSTOMER");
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
            throw new UnauthorizedAccessException("Không tìm thấy người dùng.");
        }

        return user.PersonName;
    }

    private async Task InvalidateAllGateCache()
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

    protected override Expression<Func<Gate, bool>> BuildSearchTermFilter(string searchTerm)
    {
        return g => EF.Functions.Like(g.GateName ?? "", $"%{searchTerm}%") ||
                    EF.Functions.Like(g.Model ?? "", $"%{searchTerm}%");
    }

    private string GenerateGateCode(string prefix, int sequence, int length = 6)
    {
        try
        {
            // Get current date components
            var now = DateTime.Now;
            var year = now.Year.ToString().Substring(2); // Get last 2 digits of year
            var month = now.Month.ToString().PadLeft(2, '0');
            var day = now.Day.ToString().PadLeft(2, '0');

            // Format sequence number
            var sequenceStr = sequence.ToString().PadLeft(length, '0');

            // Format: PREFIX-YYMMDD-SEQUENCE
            return $"{prefix}-{year}{month}{day}-{sequenceStr}";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating code for {EntityType}", typeof(Device).Name);
            return null;
        }
    }

    private IQueryable<Gate> ApplyOrdering(IQueryable<Gate> query, string propertyName, bool isDescending)
    {
        return propertyName.ToLower() switch
        {
            "gatename" => isDescending
                ? query.OrderByDescending(g => g.GateName)
                : query.OrderBy(g => g.GateName),
            "gatestatus" => isDescending
                ? query.OrderByDescending(g => g.Status)
                : query.OrderBy(g => g.Status),
            "model" => isDescending
                ? query.OrderByDescending(g => g.Model)
                : query.OrderBy(g => g.Model),
            "createddate" => isDescending
                ? query.OrderByDescending(g => g.CreatedDate)
                : query.OrderBy(g => g.CreatedDate),
            _ => query.OrderByDescending(g => g.CreatedDate) // Default sort
        };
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

    private async Task<bool> HasAccessToOrganization(Guid organizationId)
    {
        try
        {
            var currentUserId = GetCurrentUserId();

            // Check if user is admin
            var isAdmin = await IsUserAdmin();
            if (isAdmin)
            {
                return true;
            }

            // Check if user is owner of the organization
            var isOwner = await _organizationRepository.GetQueryable()
                .AnyAsync(o => o.Id == organizationId && o.UserID == currentUserId && !o.IsDeleted);

            if (isOwner)
            {
                return true;
            }

            // Check if user is a member of the organization
            var isMember = await _organizationMemberRepository.GetQueryable()
                .AnyAsync(m =>
                    m.OrganizationId == organizationId && m.UserId == currentUserId && m.IsActive && !m.IsDeleted);

            return isMember;
        }
        catch (Exception)
        {
            return false;
        }
    }

    // Check if user has view permission (all org members can view)
    private async Task<bool> HasViewPermission(Guid locationId, Guid companyId)
    {
        try
        {
            var currentUserId = GetCurrentUserId();

            // Check if user is admin
            var isAdmin = await IsUserAdmin();
            if (isAdmin)
            {
                return true;
            }

            // Get location info to know which company and organization it belongs to
            var location = await _unitOfWork.GetRepositoryByEntity<Location>().GetQueryable()
                .Include(l => l.Company)
                .FirstOrDefaultAsync(l => l.Id == locationId && !l.IsDeleted);

            if (location == null)
            {
                return false;
            }

            // Check if user is the owner of the organization
            var organizationId = location.Company.OrganizationID;
            var isOwner = await _organizationRepository.GetQueryable()
                .AnyAsync(o => o.Id == organizationId && o.UserID == currentUserId && !o.IsDeleted);

            if (isOwner)
            {
                return true;
            }

            // Check if user is a member of the organization
            // All members have view permissions (LocationManager, CompanyManager, and other roles)
            var isMember = await _organizationMemberRepository.GetQueryable()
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

    // Check if user has edit permission (only Admin, Owner, LocationManager)
    // CompanyManager does NOT have edit/delete permissions
    private async Task<bool> HasEditPermission(Guid locationId, Guid companyId)
    {
        try
        {
            var currentUserId = GetCurrentUserId();

            // Check if user is admin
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
            var isOwner = await _organizationRepository.GetQueryable()
                .AnyAsync(o => o.Id == organizationId && o.UserID == currentUserId && !o.IsDeleted);

            if (isOwner)
            {
                return true;
            }

            var isLocationManager = await _organizationMemberRepository.GetQueryable()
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

    #endregion
}