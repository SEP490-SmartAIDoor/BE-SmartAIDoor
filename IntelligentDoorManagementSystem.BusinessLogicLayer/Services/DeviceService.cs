using System.Linq.Expressions;
using System.Security.Claims;
using AutoMapper;
using BusinessLogicLayer.Models.Requests.DeviceRequest;
using BusinessLogicLayer.Models.Responses.DeviceResponse;
using BusinessLogicLayer.ServiceContracts;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.DeviceResponse;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.GateResponse;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.RepositoryContracts.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks.Interfaces;

namespace BusinessLogicLayer.Services;

public class DeviceService : BaseService<Device, DeviceDetailResponse, CreateOrUpdateDeviceRequest>, IDeviceService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<BaseService<Device, DeviceDetailResponse, CreateOrUpdateDeviceRequest>> _logger;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IValidator<CreateOrUpdateDeviceRequest> _createOrUpdateDeviceValidator;
    private readonly IValidator<AssignDeviceBatchRequest> _assignDeviceValidator;
    private readonly IBaseRepository<Gate> _gateRepository;
    private readonly IBaseRepository<Role> _roleRepository;

    public DeviceService(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ILogger<BaseService<Device, DeviceDetailResponse, CreateOrUpdateDeviceRequest>> logger,
        IHttpContextAccessor httpContextAccessor,
        IValidator<CreateOrUpdateDeviceRequest> createOrUpdateDeviceValidator,
        IValidator<AssignDeviceBatchRequest> assignDeviceValidator,
        IDistributedCache cache)
        : base(unitOfWork, mapper, logger, cache)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
        _httpContextAccessor = httpContextAccessor;
        _createOrUpdateDeviceValidator = createOrUpdateDeviceValidator;
        _assignDeviceValidator = assignDeviceValidator;
        _gateRepository = _unitOfWork.GetRepositoryByEntity<Gate>();
        _roleRepository = _unitOfWork.GetRepositoryByEntity<Role>();
    }

    public override async Task<BaseResponse<List<DeviceDetailResponse>>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        try
        {
            var cacheKey = GetAllItemsCacheKey();
            var devices = await GetFromCacheOrDatabase<List<DeviceDetailResponse>>(
                cacheKey,
                async () =>
                {
                    var devicesFromDb = await _repository.GetQueryable()
                        .Where(d => !d.IsDeleted)
                        .OrderByDescending(d => d.CreatedDate)
                        .Select(d => new DeviceDetailResponse(
                            d.Id,
                            d.DeviceName,
                            d.SerialNumber,
                            d.Manufacturer,
                            d.Model,
                            d.Status,
                            d.Price,
                            d.ManufactureDate,
                            d.LastMaintenanceDate,
                            d.TotalQuantity,
                            d.DeviceAssignments.Sum(da => da.AssignedQuantity),
                            d.DeviceAssignments.Select(da => new DeviceAssignmentResponse(
                                da.Gate.Id,
                                da.Gate.GateName,
                                da.Gate.GateAssignments.SingleOrDefault().Room.RoomNumber,
                                da.Gate.GateAssignments.SingleOrDefault().Room.Floor,
                                da.Gate.GateAssignments.SingleOrDefault().Room.Location.Company.CompanyName,
                                da.Gate.GateAssignments.SingleOrDefault().Room.Location.Company.Organization
                                    .OrganizationName,
                                da.AssignedQuantity,
                                da.InstallDate
                            )).ToList()
                        ))
                        .ToListAsync(cancellationToken);
                    return devicesFromDb;
                });

            return BaseResponse<List<DeviceDetailResponse>>.SuccessResult(devices);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving devices");
            return BaseResponse<List<DeviceDetailResponse>>.ErrorResult("Error retrieving devices");
        }
    }

    public override async Task<BaseResponse<DeviceDetailResponse>> GetByIdAsync(Guid id)
    {
        try
        {
            var cacheKey = GetItemCacheKey(id);
            var device = await GetFromCacheOrDatabase<DeviceDetailResponse>(
                cacheKey,
                async () =>
                {
                    var deviceFromDb = await _repository.GetQueryable()
                        .Where(d => d.Id == id && !d.IsDeleted)
                        .Select(d => new DeviceDetailResponse(
                            d.Id,
                            d.DeviceName,
                            d.SerialNumber,
                            d.Manufacturer,
                            d.Model,
                            d.Status,
                            d.Price,
                            d.ManufactureDate,
                            d.LastMaintenanceDate,
                            d.TotalQuantity,
                            d.DeviceAssignments.Sum(da => da.AssignedQuantity),
                            d.DeviceAssignments.Select(da => new DeviceAssignmentResponse(
                                da.Gate.Id,
                                da.Gate.GateName,
                                da.Gate.GateAssignments.SingleOrDefault().Room.RoomNumber,
                                da.Gate.GateAssignments.SingleOrDefault().Room.Floor,
                                da.Gate.GateAssignments.SingleOrDefault().Room.Location.Company.CompanyName,
                                da.Gate.GateAssignments.SingleOrDefault().Room.Location.Company.Organization
                                    .OrganizationName,
                                da.AssignedQuantity,
                                da.InstallDate
                            )).ToList()
                        ))
                        .SingleOrDefaultAsync();

                    if (deviceFromDb == null)
                        return null;

                    return deviceFromDb;
                });

            if (device == null)
                return BaseResponse<DeviceDetailResponse>.ErrorResult($"Device not found");

            return BaseResponse<DeviceDetailResponse>.SuccessResult(device);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in GetByIdAsync for Device with ID {Id}", id);
            return BaseResponse<DeviceDetailResponse>.ErrorResult($"Error retrieving device");
        }
    }

    public async Task<BaseResponse<List<GateDetailResponse>>> GetAllActiveGatesAsync(
        CancellationToken cancellationToken = default)
    {
        try
        {
            var activeGates = await _gateRepository.GetQueryable()
                .Where(g => !g.IsDeleted && g.Status == GateStatus.ACTIVE)
                .OrderByDescending(g => g.CreatedDate)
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

            return BaseResponse<List<GateDetailResponse>>.SuccessResult(activeGates);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving active gates");
            return BaseResponse<List<GateDetailResponse>>.ErrorResult("Error retrieving active gates");
        }
    }

    public override async Task<BaseListResponse<DeviceDetailResponse>> GetPagedListAsync(
        Expression<Func<Device, bool>> filter = null,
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

            var pagedResult = await GetFromCacheOrDatabase<BaseListResponse<DeviceDetailResponse>>(
                cacheKey,
                async () =>
                {
                    var query = _repository.GetQueryable()
                        .Where(d => !d.IsDeleted);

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

                    var devices = await query
                        .OrderByDescending(d => d.CreatedDate)
                        .Skip((pageIndex - 1) * pageSize)
                        .Take(pageSize)
                        .Select(d => new DeviceDetailResponse(
                            d.Id,
                            d.DeviceName,
                            d.SerialNumber,
                            d.Manufacturer,
                            d.Model,
                            d.Status,
                            d.Price,
                            d.ManufactureDate,
                            d.LastMaintenanceDate,
                            d.TotalQuantity,
                            d.DeviceAssignments.Sum(da => da.AssignedQuantity),
                            d.DeviceAssignments.Select(da => new DeviceAssignmentResponse(
                                da.Gate.Id,
                                da.Gate.GateName,
                                da.Gate.GateAssignments.SingleOrDefault().Room.RoomNumber,
                                da.Gate.GateAssignments.SingleOrDefault().Room.Floor,
                                da.Gate.GateAssignments.SingleOrDefault().Room.Location.Company.CompanyName,
                                da.Gate.GateAssignments.SingleOrDefault().Room.Location.Company.Organization
                                    .OrganizationName,
                                da.AssignedQuantity,
                                da.InstallDate
                            )).ToList()
                        ))
                        .ToListAsync(cancellationToken);

                    return BaseListResponse<DeviceDetailResponse>.SuccessResult(
                        data: devices,
                        totalCount: totalCount,
                        pageSize: pageSize,
                        currentPage: pageIndex
                    );
                });

            return pagedResult;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in GetPagedListAsync for Device");
            return BaseListResponse<DeviceDetailResponse>.ErrorResult("Error retrieving paged device list");
        }
    }

    public override async Task<BaseResponse<DeviceDetailResponse>> CreateAsync(CreateOrUpdateDeviceRequest request)
    {
        try
        {
            if (!IsUserAdmin())
            {
                return BaseResponse<DeviceDetailResponse>.ErrorResult("Only ADMIN can create devices");
            }

            if (request == null)
                throw new ArgumentNullException(nameof(request));

            ValidationResult createOrUpdateDeviceRequestValidationResult =
                await _createOrUpdateDeviceValidator.ValidateAsync(request);
            if (!createOrUpdateDeviceRequestValidationResult.IsValid)
            {
                string errors = string.Join(", ",
                    createOrUpdateDeviceRequestValidationResult.Errors
                        .Select(temp => temp.ErrorMessage));
                throw new ArgumentException(errors);
            }

            if (await _repository.GetQueryable()
                    .AnyAsync(d => d.SerialNumber == request.SerialNumber && !d.IsDeleted))
            {
                return BaseResponse<DeviceDetailResponse>.ErrorResult(
                    $"Device with serial number {request.SerialNumber} already exists");
            }

            var device = _mapper.Map<Device>(request);
            device.Code = GenerateCode(typeof(Device).Name.ToUpper());
            device.CreatedDate = GetLocalTime();
            device.CreatedBy = await GetAdminRoleName();

            await _repository.AddAsync(device);
            var result = await _unitOfWork.SaveChangesAsync();
            if (!result)
                return BaseResponse<DeviceDetailResponse>.ErrorResult("Error saving device");

            await InvalidateAllDeviceCache();

            return BaseResponse<DeviceDetailResponse>.SuccessResult(
                null,
                $"Device {device.DeviceName} has been successfully created"
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating device");
            return BaseResponse<DeviceDetailResponse>.ErrorResult("Error creating device");
        }
    }

    public override async Task<BaseResponse<DeviceDetailResponse>> UpdateAsync(
        Guid id,
        CreateOrUpdateDeviceRequest request)
    {
        try
        {
            if (!IsUserAdmin())
            {
                return BaseResponse<DeviceDetailResponse>.ErrorResult("Only ADMIN can update devices");
            }

            if (request == null)
                throw new ArgumentNullException(nameof(request));

            ValidationResult createOrUpdateDeviceRequestValidationResult =
                await _createOrUpdateDeviceValidator.ValidateAsync(request);
            if (!createOrUpdateDeviceRequestValidationResult.IsValid)
            {
                string errors = string.Join(", ",
                    createOrUpdateDeviceRequestValidationResult.Errors
                        .Select(temp => temp.ErrorMessage));
                throw new ArgumentException(errors);
            }

            var device = await _repository.GetQueryable()
                .Include(d => d.DeviceAssignments)
                .FirstOrDefaultAsync(d => d.Id == id);

            if (device == null)
                return BaseResponse<DeviceDetailResponse>.ErrorResult("Device not found");

            if (device.SerialNumber != request.SerialNumber &&
                await _repository.GetQueryable()
                    .AnyAsync(d => d.SerialNumber == request.SerialNumber && !d.IsDeleted))
            {
                return BaseResponse<DeviceDetailResponse>.ErrorResult(
                    $"Device with serial number {request.SerialNumber} already exists");
            }

            int totalAssigned = device.DeviceAssignments.Sum(da => da.AssignedQuantity);
            if (request.Quantity < totalAssigned)
            {
                return BaseResponse<DeviceDetailResponse>.ErrorResult(
                    $"Cannot reduce quantity below number of assigned devices ({totalAssigned})");
            }

            _mapper.Map(request, device);

            if (request.Status.HasValue)
            {
                if (request.Status == DeviceStatus.MAINTENANCE && totalAssigned > 0)
                {
                    return BaseResponse<DeviceDetailResponse>.ErrorResult(
                        "Cannot set device to maintenance while it has assigned units");
                }

                device.Status = request.Status.Value;
            }

            device.LastUpdatedDate = GetLocalTime();
            device.LastUpdatedBy = await GetAdminRoleName();

            await _repository.UpdateAsync(device);
            var result = await _unitOfWork.SaveChangesAsync();
            if (!result)
                return BaseResponse<DeviceDetailResponse>.ErrorResult("Error updating device");

            await InvalidateAllDeviceCache();

            return BaseResponse<DeviceDetailResponse>.SuccessResult(
                null,
                "Device updated successfully"
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating device with ID {Id}", id);
            return BaseResponse<DeviceDetailResponse>.ErrorResult("Error updating device");
        }
    }

    public async Task<BaseResponse<DeviceDetailResponse>> AssignBatchToGateAsync(
        Guid id,
        List<AssignDeviceBatchRequest> batchRequest)
    {
        try
        {
            if (!IsUserAdmin())
            {
                return BaseResponse<DeviceDetailResponse>.ErrorResult("Only ADMIN can assign devices");
            }
            
            if (batchRequest == null)
                throw new ArgumentNullException(nameof(batchRequest));

            foreach (var request in batchRequest)
            {
                ValidationResult assignDeviceRequestValidationResult =
                    await _assignDeviceValidator.ValidateAsync(request);
                if (!assignDeviceRequestValidationResult.IsValid)
                {
                    string errors = string.Join(", ",
                        assignDeviceRequestValidationResult.Errors
                            .Select(temp => temp.ErrorMessage));
                    throw new ArgumentException(errors);
                }
            }

            var device = await _repository.GetQueryable()
                .Include(d => d.DeviceAssignments)
                .FirstOrDefaultAsync(d => d.Id == id && !d.IsDeleted);

            if (device == null)
                return BaseResponse<DeviceDetailResponse>.ErrorResult("Device not found");

            // Check if enough devices are available
            int totalCurrentlyAssigned = device.DeviceAssignments.Sum(da => da.AssignedQuantity);
            int totalNewRequested = batchRequest.Sum(r => r.Quantity);
            int availableQuantity = device.TotalQuantity - totalCurrentlyAssigned;

            if (availableQuantity < totalNewRequested)
                return BaseResponse<DeviceDetailResponse>.ErrorResult(
                    $"Not enough available devices. Requested: {totalNewRequested}, Available: {availableQuantity}");

            if (device.Status == DeviceStatus.MAINTENANCE)
                return BaseResponse<DeviceDetailResponse>.ErrorResult(
                    $"Device {device.DeviceName} is under maintenance and cannot be installed");

            var gateIds = batchRequest.Select(r => r.GateID).Distinct().ToList();
            var gates = await _gateRepository.GetQueryable()
                .Where(g => gateIds.Contains(g.Id) && !g.IsDeleted)
                .Select(g => new
                {
                    Gate = g,
                    RoomInfo = g.GateAssignments
                        .Where(ga => !ga.IsDeleted)
                        .Select(ga => new
                        {
                            Room = ga.Room,
                            Company = ga.Room.Location.Company,
                            Organization = ga.Room.Location.Company.Organization
                        })
                        .FirstOrDefault(),
                    DeviceAssignments = g.DeviceAssignments
                        .Where(da => !da.IsDeleted)
                })
                .ToListAsync();

            if (gates.Count != gateIds.Count)
                return BaseResponse<DeviceDetailResponse>.ErrorResult("One or more gates not found");

            var deviceAssignmentRepo = _unitOfWork.GetRepositoryByEntity<DeviceAssignment>();
            var now = GetLocalTime();
            var userId = await GetAdminRoleName();

            foreach (var gateInfo in gates)
            {
                var gate = gateInfo.Gate;
                if (gate.Status != GateStatus.ACTIVE)
                    return BaseResponse<DeviceDetailResponse>.ErrorResult($"Gate {gate.GateName} is not active");

                if (gateInfo.RoomInfo == null)
                    return BaseResponse<DeviceDetailResponse>.ErrorResult(
                        $"Gate {gate.GateName} must be assigned to a room before devices can be assigned");

                if (gateInfo.RoomInfo.Company == null)
                    return BaseResponse<DeviceDetailResponse>.ErrorResult(
                        $"Gate {gate.GateName} must belong to a valid company location");

                // Get all requests for this gate
                var requestsForGate = batchRequest.Where(r => r.GateID == gate.Id).ToList();
                foreach (var request in requestsForGate)
                {
                    var gateAssignedDevices = gateInfo.DeviceAssignments.Sum(da => da.AssignedQuantity);
                    if (gateAssignedDevices + request.Quantity > gate.TotalQuantity)
                    {
                        return BaseResponse<DeviceDetailResponse>.ErrorResult(
                            $"Gate {gate.GateName} has insufficient capacity. Available: {gate.TotalQuantity - gateAssignedDevices}");
                    }

                    // Check for existing assignment to this gate
                    var existingAssignment = device.DeviceAssignments
                        .FirstOrDefault(da => da.GateID == gate.Id);

                    if (existingAssignment != null)
                    {
                        existingAssignment.AssignedQuantity += request.Quantity;
                        existingAssignment.LastUpdatedDate = now;
                        existingAssignment.LastUpdatedBy = userId;
                    }
                    else
                    {
                        var newAssignment = new DeviceAssignment
                        {
                            DeviceID = device.Id,
                            GateID = request.GateID,
                            AssignedQuantity = request.Quantity,
                            InstallDate = request.InstallDate,
                            InstalledBy = userId,
                            CreatedDate = now,
                            CreatedBy = userId
                        };
                        await deviceAssignmentRepo.AddAsync(newAssignment);
                        device.DeviceAssignments.Add(newAssignment);
                    }
                }
            }

            int totalFinalAssigned = device.DeviceAssignments.Sum(da => da.AssignedQuantity);
            device.Status = totalFinalAssigned == device.TotalQuantity
                ? DeviceStatus.INSTALLED
                : DeviceStatus.AVAILABLE;

            device.LastUpdatedDate = now;
            device.LastUpdatedBy = userId;

            await _repository.UpdateAsync(device);
            var result = await _unitOfWork.SaveChangesAsync();
            if (!result)
                return BaseResponse<DeviceDetailResponse>.ErrorResult("Error assigning devices");

            await InvalidateCache(GetAllItemsCacheKey(), GetItemCacheKey(id));

            return BaseResponse<DeviceDetailResponse>.SuccessResult(
                null,
                $"Successfully assigned devices. Total assigned: {totalFinalAssigned}. " +
                $"Remaining available: {device.TotalQuantity - totalFinalAssigned}. " +
                $"Status: {device.Status}"
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in AssignToGateAsync for Device with ID {Id}", id);
            return BaseResponse<DeviceDetailResponse>.ErrorResult("Error assigning device to gate");
        }
    }

    public override async Task<BaseResponse<bool>> DeleteAsync(Guid id)
    {
        try
        {
            var device = await _repository.GetQueryable()
                .Include(d => d.DeviceAssignments)
                .FirstOrDefaultAsync(d => d.Id == id);

            if (device == null)
                return BaseResponse<bool>.ErrorResult("Device not found");

            if (device.DeviceAssignments.Any())
                return BaseResponse<bool>.ErrorResult("Cannot delete device that has assigned units");

            if (device.Status == DeviceStatus.INSTALLED)
                return BaseResponse<bool>.ErrorResult("Cannot delete device that is installed");

            var result = await base.DeleteAsync(id);

            if (result.Success)
            {
                await InvalidateAllDeviceCache();
            }

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in DeleteAsync for Device with ID {Id}", id);
            return BaseResponse<bool>.ErrorResult("Error deleting device");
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

    private async Task InvalidateAllDeviceCache()
    {
        await InvalidateCache(GetAllItemsCacheKey());
        await InvalidatePagedCache();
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

    protected override Expression<Func<Device, bool>> BuildSearchTermFilter(string searchTerm)
    {
        return d => EF.Functions.Like(d.DeviceName ?? "", $"%{searchTerm}%") ||
                    EF.Functions.Like(d.SerialNumber ?? "", $"%{searchTerm}%") ||
                    EF.Functions.Like(d.Manufacturer ?? "", $"%{searchTerm}%") ||
                    EF.Functions.Like(d.Model ?? "", $"%{searchTerm}%");
    }

    #endregion
}