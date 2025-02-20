using System.Linq.Dynamic.Core;
using System.Linq.Expressions;
using System.Security.Claims;
using AutoMapper;
using AutoMapper.QueryableExtensions;
using BusinessLogicLayer.Helpers;
using BusinessLogicLayer.Models.Requests.GateRequest;
using BusinessLogicLayer.ServiceContracts;
using FluentValidation;
using FluentValidation.Results;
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
    private readonly IBaseRepository<Room> _roomRepository;
    private readonly IBaseRepository<Role> _roleRepository;
    private readonly IBaseRepository<GateAssignment> _gateAssignmentRepository;

    public GateService(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ILogger<BaseService<Gate, GateDetailResponse, CreateOrUpdateGateRequest>> logger,
        IHttpContextAccessor httpContextAccessor,
        IValidator<CreateOrUpdateGateRequest> createOrUpdateGateValidator,
        IValidator<AssignGateBatchRequest> assignGateValidator,
        IDistributedCache cache)
        : base(unitOfWork, mapper, logger, cache)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
        _httpContextAccessor = httpContextAccessor;
        _createOrUpdateGateValidator = createOrUpdateGateValidator;
        _assignGateValidator = assignGateValidator;
        _roomRepository = _unitOfWork.GetRepositoryByEntity<Room>();
        _roleRepository = _unitOfWork.GetRepositoryByEntity<Role>();
        _gateAssignmentRepository = _unitOfWork.GetRepositoryByEntity<GateAssignment>();
    }

    public override async Task<BaseResponse<GateDetailResponse>> GetByIdAsync(Guid id)
    {
        try
        {
            var cacheKey = GetItemCacheKey(id);
            var gate = await GetFromCacheOrDatabase<GateDetailResponse>(
                cacheKey,
                async () =>
                {
                    var gateFromDb = await _repository.GetQueryable()
                        .Where(g => g.Id == id && !g.IsDeleted)
                        .Select(g => new GateDetailResponse(
                            g.Id,
                            g.GateName,
                            g.Status,
                            g.Price,
                            g.Model,
                            g.LastMaintenanceDate,
                            g.TotalQuantity,
                            g.GateAssignments.Sum(ga => ga.AssignedQuantity),
                            g.GateAssignments.Select(ga => new GateAssignmentResponse(
                                ga.Room.Id,
                                ga.Room.RoomNumber,
                                ga.Room.Floor,
                                ga.Room.Location.Address,
                                ga.Room.Location.Company.CompanyName,
                                ga.Room.Location.Company.Organization.OrganizationName,
                                ga.InstallDate,
                                ga.AssignedQuantity,
                                ga.AssignedPermissionLevel,
                                ga.AssignedGateDirection
                            )).ToList()
                        ))
                        .SingleOrDefaultAsync();

                    if (gateFromDb == null)
                        return null;

                    return gateFromDb;
                });

            if (gate == null)
                return BaseResponse<GateDetailResponse>.ErrorResult($"Gate not found");

            return BaseResponse<GateDetailResponse>.SuccessResult(gate);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in GetByIdAsync for Gate with ID {Id}", id);
            return BaseResponse<GateDetailResponse>.ErrorResult($"Error retrieving gate");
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

                    var totalCount = await query.CountAsync(cancellationToken);

                    var gates = await query
                        .OrderByDescending(g => g.CreatedDate)
                        .Skip((pageIndex - 1) * pageSize)
                        .Take(pageSize)
                        .Select(g => new GateDetailResponse(
                            g.Id,
                            g.GateName,
                            g.Status,
                            g.Price,
                            g.Model,
                            g.LastMaintenanceDate,
                            g.TotalQuantity,
                            g.GateAssignments.Sum(ga => ga.AssignedQuantity),
                            g.GateAssignments.Select(ga => new GateAssignmentResponse(
                                ga.Room.Id,
                                ga.Room.RoomNumber,
                                ga.Room.Floor,
                                ga.Room.Location.Address,
                                ga.Room.Location.Company.CompanyName,
                                ga.Room.Location.Company.Organization.OrganizationName,
                                ga.InstallDate,
                                ga.AssignedQuantity,
                                ga.AssignedPermissionLevel,
                                ga.AssignedGateDirection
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
            _logger.LogError(ex, "Error in GetPagedListAsync for Gate");
            return BaseListResponse<GateDetailResponse>.ErrorResult("Error retrieving paged gate list");
        }
    }

    public override async Task<BaseResponse<GateDetailResponse>> CreateAsync(CreateOrUpdateGateRequest request)
    {
        try
        {
            if (!IsUserAdmin())
            {
                return BaseResponse<GateDetailResponse>.ErrorResult("Only ADMIN can create gates");
            }

            if (request == null)
                throw new ArgumentNullException(nameof(request));

            ValidationResult createOrUpdateGateRequestValidationResult =
                await _createOrUpdateGateValidator.ValidateAsync(request);
            if (!createOrUpdateGateRequestValidationResult.IsValid)
            {
                string errors = string.Join(", ",
                    createOrUpdateGateRequestValidationResult.Errors
                        .Select(temp => temp.ErrorMessage));
                throw new ArgumentException(errors);
            }

            // Check if gate with same name exists
            if (await _repository.GetQueryable()
                    .AnyAsync(g => g.GateName == request.GateName && !g.IsDeleted))
            {
                return BaseResponse<GateDetailResponse>.ErrorResult(
                    $"Gate with name {request.GateName} already exists");
            }

            var gate = _mapper.Map<Gate>(request);
            // if (gate.PermissionLevel == default)
            // {
            //     gate.PermissionLevel = PermissionLevel.BASIC;
            // }

            gate.Code = GenerateCode(typeof(Gate).Name.ToUpper());
            gate.CreatedDate = GetLocalTime();
            gate.CreatedBy = await GetAdminRoleName();

            await _repository.AddAsync(gate);
            var result = await _unitOfWork.SaveChangesAsync();
            if (!result)
                return BaseResponse<GateDetailResponse>.ErrorResult("Error saving gate");

            await InvalidateAllGateCache();

            return BaseResponse<GateDetailResponse>.SuccessResult(
                null,
                $"Gate {gate.GateName} has been successfully created"
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating gate");
            return BaseResponse<GateDetailResponse>.ErrorResult("Error creating gate");
        }
    }

    public override async Task<BaseResponse<GateDetailResponse>> UpdateAsync(
        Guid id,
        CreateOrUpdateGateRequest request)
    {
        try
        {
            if (!IsUserAdmin())
            {
                return BaseResponse<GateDetailResponse>.ErrorResult("Only ADMIN can update gates");
            }

            if (request == null)
                throw new ArgumentNullException(nameof(request));

            ValidationResult createOrUpdateGateRequestValidationResult =
                await _createOrUpdateGateValidator.ValidateAsync(request);
            if (!createOrUpdateGateRequestValidationResult.IsValid)
            {
                string errors = string.Join(", ",
                    createOrUpdateGateRequestValidationResult.Errors
                        .Select(temp => temp.ErrorMessage));
                throw new ArgumentException(errors);
            }

            var gate = await _repository.GetQueryable()
                .Include(g => g.GateAssignments)
                .FirstOrDefaultAsync(g => g.Id == id);

            if (gate == null)
                return BaseResponse<GateDetailResponse>.ErrorResult("Gate not found");

            if (gate.GateName != request.GateName &&
                await _repository.GetQueryable()
                    .AnyAsync(g => g.GateName == request.GateName && !g.IsDeleted))
            {
                return BaseResponse<GateDetailResponse>.ErrorResult(
                    $"Gate with name {request.GateName} already exists");
            }

            int totalAssigned = gate.GateAssignments.Sum(ga => ga.AssignedQuantity);
            if (request.Quantity < totalAssigned)
            {
                return BaseResponse<GateDetailResponse>.ErrorResult(
                    $"Cannot reduce quantity below number of assigned gates ({totalAssigned})");
            }

            _mapper.Map(request, gate);

            if (request.GateStatus.HasValue)
            {
                if (request.GateStatus == GateStatus.MAINTENANCE && totalAssigned > 0)
                {
                    return BaseResponse<GateDetailResponse>.ErrorResult(
                        "Cannot set gate to maintenance while it has assigned units");
                }

                gate.Status = request.GateStatus.Value;
            }

            gate.LastUpdatedDate = GetLocalTime();
            gate.LastUpdatedBy = await GetAdminRoleName();

            await _repository.UpdateAsync(gate);
            var result = await _unitOfWork.SaveChangesAsync();
            if (!result)
                return BaseResponse<GateDetailResponse>.ErrorResult("Error updating gate");

            await InvalidateAllGateCache();

            return BaseResponse<GateDetailResponse>.SuccessResult(
                null,
                "Gate updated successfully"
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating gate with ID {Id}", id);
            return BaseResponse<GateDetailResponse>.ErrorResult("Error updating gate");
        }
    }

    public async Task<BaseResponse<GateDetailResponse>> AssignBatchToRoomAsync(
        Guid id,
        List<AssignGateBatchRequest> batchRequest)
    {
        try
        {
            if (!IsUserAdmin())
            {
                return BaseResponse<GateDetailResponse>.ErrorResult("Only ADMIN can assign gates");
            }

            if (batchRequest == null)
                throw new ArgumentNullException(nameof(batchRequest));

            foreach (var request in batchRequest)
            {
                ValidationResult assignGateRequestValidationResult =
                    await _assignGateValidator.ValidateAsync(request);
                if (!assignGateRequestValidationResult.IsValid)
                {
                    string errors = string.Join(", ",
                        assignGateRequestValidationResult.Errors
                            .Select(temp => temp.ErrorMessage));
                    throw new ArgumentException(errors);
                }
            }

            var gate = await _repository.GetQueryable()
                .Include(g => g.GateAssignments)
                .FirstOrDefaultAsync(g => g.Id == id && !g.IsDeleted);

            if (gate == null)
                return BaseResponse<GateDetailResponse>.ErrorResult("Gate not found");

            // Check if enough gates are available
            int totalCurrentlyAssigned = gate.GateAssignments.Sum(ga => ga.AssignedQuantity);
            int totalNewRequested = batchRequest.Sum(r => r.Quantity);
            int availableQuantity = gate.TotalQuantity - totalCurrentlyAssigned;

            if (availableQuantity < totalNewRequested)
                return BaseResponse<GateDetailResponse>.ErrorResult(
                    $"Not enough available gates. Requested: {totalNewRequested}, Available: {availableQuantity}");

            if (gate.Status != GateStatus.ACTIVE)
                return BaseResponse<GateDetailResponse>.ErrorResult(
                    $"Gate {gate.GateName} is not active and cannot be installed");

            var roomIds = batchRequest.Select(r => r.RoomID).Distinct().ToList();
            var rooms = await _roomRepository.GetQueryable()
                .Where(r => roomIds.Contains(r.Id) && !r.IsDeleted)
                .Select(r => new
                {
                    Room = r,
                    LocationInfo = new
                    {
                        Location = r.Location,
                        Company = r.Location.Company,
                        Organization = r.Location.Company.Organization
                    },
                    GateAssignments = r.GateAssignments.Where(ga => !ga.IsDeleted)
                })
                .ToListAsync();

            if (rooms.Count != roomIds.Count)
                return BaseResponse<GateDetailResponse>.ErrorResult("One or more rooms not found");

            var now = GetLocalTime();
            var userId = await GetAdminRoleName();

            foreach (var roomInfo in rooms)
            {
                var room = roomInfo.Room;

                if (roomInfo.LocationInfo?.Company == null)
                    return BaseResponse<GateDetailResponse>.ErrorResult(
                        $"Room {room.RoomNumber} must belong to a valid company location");

                // Get all requests for this room
                var requestsForRoom = batchRequest.Where(r => r.RoomID == room.Id).ToList();
                foreach (var request in requestsForRoom)
                {
                    var existingAssignment = gate.GateAssignments.FirstOrDefault(ga => ga.RoomID == room.Id);

                    if (existingAssignment != null)
                    {
                        // Nếu đã có assignment, kiểm tra cấu hình có khớp với request không
                        if (existingAssignment.AssignedPermissionLevel != request.PermissionLevel ||
                            existingAssignment.AssignedGateDirection != request.Direction)
                        {
                            return BaseResponse<GateDetailResponse>.ErrorResult(
                                $"Configuration mismatch for room {room.RoomNumber}. " +
                                $"Existing assignment uses PermissionLevel '{existingAssignment.AssignedPermissionLevel}' and GateDirection '{existingAssignment.AssignedGateDirection}', " +
                                $"but request has PermissionLevel '{request.PermissionLevel}' and GateDirection '{request.Direction}'.");
                        }

                        existingAssignment.AssignedQuantity += request.Quantity;
                        existingAssignment.LastUpdatedDate = now;
                        existingAssignment.LastUpdatedBy = userId;
                    }
                    else
                    {
                        var newAssignment = new GateAssignment
                        {
                            GateID = gate.Id,
                            RoomID = request.RoomID,
                            AssignedQuantity = request.Quantity,
                            InstallDate = request.InstallDate,
                            InstalledBy = userId,
                            CreatedDate = now,
                            CreatedBy = await GetAdminRoleName(),
                            AssignedPermissionLevel = request.PermissionLevel,
                            AssignedGateDirection = request.Direction
                        };
                        await _gateAssignmentRepository.AddAsync(newAssignment);
                        gate.GateAssignments.Add(newAssignment);
                    }
                }
            }

            int totalFinalAssigned = gate.GateAssignments.Sum(ga => ga.AssignedQuantity);

            gate.LastUpdatedDate = now;
            gate.LastUpdatedBy = userId;

            await _repository.UpdateAsync(gate);
            var result = await _unitOfWork.SaveChangesAsync();
            if (!result)
                return BaseResponse<GateDetailResponse>.ErrorResult("Error assigning gates");

            await InvalidateCache(GetAllItemsCacheKey(), GetItemCacheKey(id));

            return BaseResponse<GateDetailResponse>.SuccessResult(
                null,
                $"Successfully assigned gates. Total assigned: {totalFinalAssigned}. " +
                $"Remaining available: {gate.TotalQuantity - totalFinalAssigned}."
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in AssignToRoomAsync for Gate with ID {Id}", id);
            return BaseResponse<GateDetailResponse>.ErrorResult("Error assigning gate to room");
        }
    }

    public async Task<BaseListResponse<GateDetailResponse>> GetGatesByRoom(Guid roomId, int pageNumber, int pageSize, string sortBy, string sortDirection, string searchTerm)
    {
        var gateRepository = _unitOfWork.GetRepositoryByEntity<Gate>();
        var currentUserId = GetCurrentUserId();
        var query = gateRepository.GetQueryable()
            .AsNoTracking();
        
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            query = query.Where(g => g.GateName.Contains(searchTerm)
                                     || g.Status.ToString().Contains(searchTerm));
        }
        
        query = query.Include(g => g.GateAssignments)
            .ThenInclude(ga => ga.Room)
            .ThenInclude(r => r.Location)
            .ThenInclude(l => l.Company)
            .ThenInclude(c => c.Organization);
        
        query = query.Where(g => g.GateAssignments.Any(ga => ga.RoomID == roomId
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

    public override async Task<BaseResponse<bool>> DeleteAsync(Guid id)
    {
        try
        {
            var gate = await _repository.GetQueryable()
                .Include(g => g.GateAssignments)
                .FirstOrDefaultAsync(g => g.Id == id);

            if (gate == null)
                return BaseResponse<bool>.ErrorResult("Gate not found");

            if (gate.GateAssignments.Any())
                return BaseResponse<bool>.ErrorResult("Cannot delete gate that has assigned units");

            var result = await base.DeleteAsync(id);

            if (result.Success)
            {
                await InvalidateAllGateCache();
            }

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in DeleteAsync for Gate with ID {Id}", id);
            return BaseResponse<bool>.ErrorResult("Error deleting gate");
        }
    }

    #region Helper Method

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

    private Guid GetCurrentUserId()
    {
        return Guid.Parse(UserHelper.GetCurrentUserId(_httpContextAccessor.HttpContext));
    }

    private bool IsUserAdmin()
    {
        try
        {
            var user = GetAuthenticatedUser();
            var isAdmin = user.IsInRole("ADMIN");
            _logger.LogInformation("User roles: {Roles}",
                string.Join(", ", user.Claims.Where(c => c.Type == ClaimTypes.Role).Select(c => c.Value)));
            return isAdmin;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }

    private async Task<string> GetAdminRoleName()
    {
        try
        {
            var adminRole = await _roleRepository.GetQueryable()
                .FirstOrDefaultAsync(r => r.RoleName == "ADMIN");

            return adminRole?.RoleName ?? "ADMIN";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting admin role name");
            return "ADMIN";
        }
    }

    private async Task InvalidateAllGateCache()
    {
        await InvalidateCache(GetAllItemsCacheKey());
        await InvalidatePagedCache();
    }

    protected override Expression<Func<Gate, bool>> BuildSearchTermFilter(string searchTerm)
    {
        return g => EF.Functions.Like(g.GateName ?? "", $"%{searchTerm}%") ||
                    EF.Functions.Like(g.Model ?? "", $"%{searchTerm}%") ||
                    g.GateAssignments.Any(ga =>
                        EF.Functions.Like(ga.Room.RoomNumber ?? "", $"%{searchTerm}%")) ||
                    g.GateAssignments.Any(ga =>
                        EF.Functions.Like(ga.Room.Floor ?? "", $"%{searchTerm}%")) ||
                    g.GateAssignments.Any(ga =>
                        EF.Functions.Like(ga.Room.Location.Company.CompanyName ?? "", $"%{searchTerm}%")) ||
                    g.GateAssignments.Any(ga =>
                        EF.Functions.Like(ga.Room.Location.Company.Organization.OrganizationName ?? "",
                            $"%{searchTerm}%"));
    }

    #endregion
}