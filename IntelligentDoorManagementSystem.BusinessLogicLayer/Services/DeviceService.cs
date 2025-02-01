using System.Security.Claims;
using AutoMapper;
using BusinessLogicLayer.Models.Requests.DeviceRequest;
using BusinessLogicLayer.Models.Responses.DeviceResponse;
using BusinessLogicLayer.ServiceContracts;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.DeviceResponse;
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

    public DeviceService(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ILogger<BaseService<Device, DeviceDetailResponse, CreateOrUpdateDeviceRequest>> logger,
        IHttpContextAccessor httpContextAccessor,
        IValidator<CreateOrUpdateDeviceRequest> createOrUpdateDeviceValidator,
        IValidator<AssignDeviceBatchRequest> assignDeviceValidator)
        : base(unitOfWork, mapper, logger)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
        _httpContextAccessor = httpContextAccessor;
        _createOrUpdateDeviceValidator = createOrUpdateDeviceValidator;
        _assignDeviceValidator = assignDeviceValidator;
        _gateRepository = _unitOfWork.GetRepositoryByEntity<Gate>();
    }

    public override async Task<BaseResponse<List<DeviceDetailResponse>>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        try
        {
            var devices = await _repository.GetQueryable()
                .Where(d => !d.IsDeleted)
                .Select(d => new DeviceDetailResponse(
                    d.Id,
                    d.DeviceName,
                    d.SerialNumber,
                    d.DeviceAssigments.OrderByDescending(da => da.InstallDate)
                        .Select(da => da.InstallDate)
                        .FirstOrDefault(),
                    d.Manufacturer,
                    d.Model,
                    d.Status,
                    d.Price,
                    d.ManufactureDate,
                    d.LastMaintenanceDate,
                    d.TotalQuantity,
                    d.DeviceAssigments.Sum(da => da.AssignedQuantity),
                    d.DeviceAssigments.Select(da => new DeviceAssignmentResponse(
                        da.Gate.Id,
                        da.Gate.GateName,
                        da.Gate.Room.RoomNumber,
                        da.Gate.Room.Floor,
                        da.Gate.Room.Location.Company.CompanyName,
                        da.Gate.Room.Location.Company.Organization.OrganizationName,
                        da.AssignedQuantity,
                        da.InstallDate
                    )).ToList()
                ))
                .ToListAsync(cancellationToken);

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
            var device = await _repository.GetQueryable()
                .Where(d => d.Id == id && !d.IsDeleted)
                .Select(d => new DeviceDetailResponse(
                    d.Id,
                    d.DeviceName,
                    d.SerialNumber,
                    d.DeviceAssigments.OrderByDescending(da => da.InstallDate)
                        .Select(da => da.InstallDate)
                        .FirstOrDefault(),
                    d.Manufacturer,
                    d.Model,
                    d.Status,
                    d.Price,
                    d.ManufactureDate,
                    d.LastMaintenanceDate,
                    d.TotalQuantity,
                    d.DeviceAssigments.Sum(da => da.AssignedQuantity),
                    d.DeviceAssigments.Select(da => new DeviceAssignmentResponse(
                        da.Gate.Id,
                        da.Gate.GateName,
                        da.Gate.Room.RoomNumber,
                        da.Gate.Room.Floor,
                        da.Gate.Room.Location.Company.CompanyName,
                        da.Gate.Room.Location.Company.Organization.OrganizationName,
                        da.AssignedQuantity,
                        da.InstallDate
                    )).ToList()
                ))
                .SingleOrDefaultAsync();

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

    public override async Task<BaseResponse<DeviceDetailResponse>> CreateAsync(CreateOrUpdateDeviceRequest request)
    {
        try
        {
            if (!IsUserAdmin())
            {
                return BaseResponse<DeviceDetailResponse>.ErrorResult("Only ADMIN can create devices");
            }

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
            device.CreatedBy = GetCurrentUserId();

            await _repository.AddAsync(device);
            var result = await _unitOfWork.SaveChangesAsync();
            if (!result)
                return BaseResponse<DeviceDetailResponse>.ErrorResult("Error saving device");

            var createdDevice = await GetByIdAsync(device.Id);
            return BaseResponse<DeviceDetailResponse>.SuccessResult(
                createdDevice.Data,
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
                .Include(d => d.DeviceAssigments)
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

            int totalAssigned = device.DeviceAssigments.Sum(da => da.AssignedQuantity);
            if (request.Quantity < totalAssigned)
            {
                return BaseResponse<DeviceDetailResponse>.ErrorResult(
                    $"Cannot reduce quantity below number of assigned devices ({totalAssigned})");
            }

            device.DeviceName = request.DeviceName;
            device.SerialNumber = request.SerialNumber;
            device.Manufacturer = request.Manufacturer;
            device.Model = request.Model;
            device.Price = request.Price;
            device.ManufactureDate = request.ManufactureDate;
            device.TotalQuantity = request.Quantity;
            device.LastMaintenanceDate = request.LastMaintenanceDate;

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
            device.LastUpdatedBy = GetCurrentUserId();

            await _repository.UpdateAsync(device);
            var result = await _unitOfWork.SaveChangesAsync();
            if (!result)
                return BaseResponse<DeviceDetailResponse>.ErrorResult("Error updating device");

            var updatedDevice = await GetByIdAsync(id);
            return BaseResponse<DeviceDetailResponse>.SuccessResult(
                updatedDevice.Data,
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
                .Include(d => d.DeviceAssigments)
                .FirstOrDefaultAsync(d => d.Id == id && !d.IsDeleted);

            if (device == null)
                return BaseResponse<DeviceDetailResponse>.ErrorResult("Device not found");

            // Check if enough devices are available
            int totalAssigned = device.DeviceAssigments.Sum(da => da.AssignedQuantity);
            int totalRequested = batchRequest.Sum(r => r.Quantity);
            int availableQuantity = device.TotalQuantity - totalAssigned;

            if (availableQuantity < totalRequested)
                return BaseResponse<DeviceDetailResponse>.ErrorResult(
                    $"Not enough available devices. Requested: {totalRequested}, Available: {availableQuantity}");

            if (device.Status != DeviceStatus.AVAILABLE)
                return BaseResponse<DeviceDetailResponse>.ErrorResult(
                    $"Device {device.DeviceName} is not available for installation");

            var gateIds = batchRequest.Select(r => r.GateID).ToList();
            var gates = await _gateRepository.GetQueryable()
                .Where(g => gateIds.Contains(g.Id) && !g.IsDeleted)
                .ToListAsync();

            if (gates.Count != gateIds.Count)
                return BaseResponse<DeviceDetailResponse>.ErrorResult("One or more gates not found");

            foreach (var gate in gates)
            {
                if (gate.Status != GateStatus.ACTIVE)
                    return BaseResponse<DeviceDetailResponse>.ErrorResult($"Gate {gate.GateName} is not active");
            }
            
            var deviceAssigments = batchRequest.Select(request => new DeviceAssigment
            {
                DeviceID = device.Id,
                GateID = request.GateID,
                AssignedQuantity = request.Quantity,
                InstallDate = request.InstallDate,
                InstalledBy = GetCurrentUserId(),
                CreatedDate = GetLocalTime(),
                CreatedBy = GetCurrentUserId()
            }).ToList();
            
            device.Status = (totalAssigned + totalRequested) == device.TotalQuantity 
                ? DeviceStatus.INSTALLED 
                : DeviceStatus.AVAILABLE;
        
            device.LastUpdatedDate = GetLocalTime();
            device.LastUpdatedBy = GetCurrentUserId();

            var deviceAssignmentRepo = _unitOfWork.GetRepositoryByEntity<DeviceAssigment>();
            await deviceAssignmentRepo.AddRangeAsync(deviceAssigments);
            await _repository.UpdateAsync(device);

            var result = await _unitOfWork.SaveChangesAsync();
            if (!result)
                return BaseResponse<DeviceDetailResponse>.ErrorResult("Error assigning devices");

            var updatedDevice = await GetByIdAsync(id);
            return BaseResponse<DeviceDetailResponse>.SuccessResult(
                updatedDevice.Data,
                $"Successfully assigned devices to {deviceAssigments.Count} gates. " +
                $"Remaining available: {device.TotalQuantity - (totalAssigned + totalRequested)}"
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
                .Include(d => d.DeviceAssigments)
                .FirstOrDefaultAsync(d => d.Id == id);
            
            if (device == null)
                return BaseResponse<bool>.ErrorResult("Device not found");

            if (device.DeviceAssigments.Any())
                return BaseResponse<bool>.ErrorResult("Cannot delete device that has assigned units");

            if (device.Status == DeviceStatus.INSTALLED)
                return BaseResponse<bool>.ErrorResult("Cannot delete device that is installed");

            return await base.DeleteAsync(id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in DeleteAsync for Device with ID {Id}", id);
            return BaseResponse<bool>.ErrorResult("Error deleting device");
        }
    }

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

    private string GetCurrentUserId()
    {
        var user = GetAuthenticatedUser();
        var userIdClaim = user.FindFirst("uid")?.Value;
        if (string.IsNullOrEmpty(userIdClaim))
        {
            throw new UnauthorizedAccessException("User ID not found");
        }

        return userIdClaim;
    }
}