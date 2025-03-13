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
    private readonly IBaseRepository<ApplicationUser> _userRepository;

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
        _userRepository = _unitOfWork.GetRepositoryByEntity<ApplicationUser>();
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
                                da.StartDate,
                                da.EndDate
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
            return BaseResponse<List<DeviceDetailResponse>>.ErrorResult("Lỗi khi truy xuất thiết bị");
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
                                da.StartDate,
                                da.EndDate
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
            return BaseResponse<DeviceDetailResponse>.ErrorResult("Lỗi khi truy xuất thiết bị");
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
            return BaseResponse<List<GateDetailResponse>>.ErrorResult("Lỗi khi truy xuất các cổng đang hoạt động");
        }
    }

    public async Task EnableDevicesAndGatesAsync(Company company)
    {
        var deviceRepo = _unitOfWork.GetRepositoryByEntity<Device>();
        var devices = await deviceRepo.GetQueryable()
            .Where(d => d.DeviceAssignments.Any(da =>
                da.Gate.GateAssignments.Any(ga => ga.Room.Location.Company.Id == company.Id)))
            .ToListAsync();

        foreach (var device in devices)
        {
            if (device.Status != DeviceStatus.AVAILABLE)
            {
                device.Status = DeviceStatus.AVAILABLE;
                deviceRepo.Update(device);
            }
        }

        var gateAssignmentRepo = _unitOfWork.GetRepositoryByEntity<RoomGate>();
        var roomRepo = _unitOfWork.GetRepositoryByEntity<Room>();
        var rooms = await roomRepo.GetQueryable()
            .Include(r => r.GateAssignments)
            .Where(r => r.Location.Company.Id == company.Id)
            .ToListAsync();

        foreach (var room in rooms)
        {
            foreach (var gateAssignment in room.GateAssignments)
            {
                if (gateAssignment.IsDeleted)
                {
                    gateAssignment.IsDeleted = false;
                    gateAssignmentRepo.Update(gateAssignment);
                }
            }
        }

        await _unitOfWork.SaveChangesAsync();
    }

    public async Task DisableDevicesAndGatesAsync(Order order)
    {
        try
        {
            await _unitOfWork.ExecuteInTransactionAsync(async () =>
            {
                var companyRepo = _unitOfWork.GetRepositoryByEntity<Company>();
                var roomRepo = _unitOfWork.GetRepositoryByEntity<Room>();
                var gateAssignmentRepo = _unitOfWork.GetRepositoryByEntity<RoomGate>();
                var deviceRepo = _unitOfWork.GetRepositoryByEntity<Device>();

                var company = await companyRepo.GetQueryable()
                    .Include(c => c.Location)
                    .FirstOrDefaultAsync(c => c.Id == order.CompanyId);

                if (company == null)
                {
                    _logger.LogWarning("Company not found for Order {OrderId}", order.Id);
                    return;
                }

                var location = company.Location;
                if (location == null)
                {
                    _logger.LogWarning("Location not found for Company {CompanyId}", company.Id);
                    return;
                }

                var rooms = await roomRepo.GetQueryable()
                    .Include(r => r.GateAssignments)
                    .Where(r => r.LocationID == location.Id)
                    .ToListAsync();

                var gateIds = rooms.SelectMany(r => r.GateAssignments)
                    .Select(ga => ga.GateID)
                    .Distinct()
                    .ToList();

                foreach (var room in rooms)
                {
                    foreach (var gateAssignment in room.GateAssignments.ToList())
                    {
                        await gateAssignmentRepo.DeleteAsync(gateAssignment.Id);
                        _logger.LogInformation("Deleted Gate Assignment {GateAssignmentId} for Room {RoomId}",
                            gateAssignment.Id, room.Id);
                    }
                }

                await _unitOfWork.SaveChangesAsync();

                var devices = await deviceRepo.GetQueryable()
                    .Where(d => d.DeviceAssignments.Any(da => gateIds.Contains(da.GateID)))
                    .ToListAsync();

                foreach (var device in devices)
                {
                    device.Status = DeviceStatus.INACTIVE;
                    await deviceRepo.UpdateAsync(device);
                    _logger.LogInformation("Deactivated Device {DeviceId}", device.Id);
                }

                await _unitOfWork.SaveChangesAsync();

                _logger.LogInformation("Successfully disabled gate assignments and devices for Company {CompanyId}",
                    company.Id);
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error disabling devices and gate assignments for Order {OrderId}", order.Id);
            throw;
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
                                da.StartDate,
                                da.EndDate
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
            return BaseListResponse<DeviceDetailResponse>.ErrorResult(
                "Lỗi khi truy xuất danh sách thiết bị theo trang");
        }
    }

    public override async Task<BaseResponse<DeviceDetailResponse>> CreateAsync(CreateOrUpdateDeviceRequest request)
    {
        try
        {
            if (!IsUserAdmin())
            {
                return BaseResponse<DeviceDetailResponse>.ErrorResult("Chỉ ADMIN mới có thể tạo thiết bị");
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
                    $"Thiết bị với số sê-ri {request.SerialNumber} đã tồn tại");
            }
            
            var adminUser = await GetAdminUser();
            if (adminUser == null)
            {
                return BaseResponse<DeviceDetailResponse>.ErrorResult("Không tìm thấy người dùng ADMIN");
            }

            var device = _mapper.Map<Device>(request);
            device.Code = GenerateCode(typeof(Device).Name.ToUpper());
            device.CreatedDate = GetLocalTime();
            device.CreatedBy = await GetAdminRoleName();
            device.UserID = adminUser.Id;

            await _repository.AddAsync(device);
            var result = await _unitOfWork.SaveChangesAsync();
            if (!result)
                return BaseResponse<DeviceDetailResponse>.ErrorResult("Lỗi khi lưu thiết bị");

            await InvalidateAllDeviceCache();

            return BaseResponse<DeviceDetailResponse>.SuccessResult(
                null,
                $"Thiết bị {device.DeviceName} đã được tạo thành công"
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi tạo thiết bị");
            return BaseResponse<DeviceDetailResponse>.ErrorResult("Lỗi khi tạo thiết bị");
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
                return BaseResponse<DeviceDetailResponse>.ErrorResult("Chỉ ADMIN mới có thể cập nhật thiết bị");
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
                return BaseResponse<DeviceDetailResponse>.ErrorResult("Không tìm thấy thiết bị");

            if (device.SerialNumber != request.SerialNumber &&
                await _repository.GetQueryable()
                    .AnyAsync(d => d.SerialNumber == request.SerialNumber && !d.IsDeleted))
            {
                return BaseResponse<DeviceDetailResponse>.ErrorResult(
                    $"Thiết bị với số sê-ri {request.SerialNumber} đã tồn tại");
            }

            int totalAssigned = device.DeviceAssignments.Sum(da => da.AssignedQuantity);
            if (request.Quantity < totalAssigned)
            {
                return BaseResponse<DeviceDetailResponse>.ErrorResult(
                    $"Không thể giảm số lượng xuống dưới số thiết bị đã được phân công ({totalAssigned})");
            }
            
            var adminUser = await GetAdminUser();
            if (adminUser == null)
            {
                return BaseResponse<DeviceDetailResponse>.ErrorResult("Không tìm thấy người dùng ADMIN");
            }

            _mapper.Map(request, device);

            if (request.Status.HasValue)
            {
                if (request.Status == DeviceStatus.MAINTENANCE && totalAssigned > 0)
                {
                    return BaseResponse<DeviceDetailResponse>.ErrorResult(
                        "Không thể đặt thiết bị ở chế độ bảo trì khi nó có các đơn vị đã được phân công");
                }

                device.Status = request.Status.Value;
            }

            device.LastUpdatedDate = GetLocalTime();
            device.LastUpdatedBy = await GetAdminRoleName();
            device.UserID = adminUser.Id;

            await _repository.UpdateAsync(device);
            var result = await _unitOfWork.SaveChangesAsync();
            if (!result)
                return BaseResponse<DeviceDetailResponse>.ErrorResult("Lỗi khi cập nhật thiết bị");

            await InvalidateAllDeviceCache();

            return BaseResponse<DeviceDetailResponse>.SuccessResult(
                null,
                "Cập nhật thiết bị thành công"
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi cập nhật thiết bị với {Id}", id);
            return BaseResponse<DeviceDetailResponse>.ErrorResult("Lỗi khi cập nhật thiết bị");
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
                return BaseResponse<DeviceDetailResponse>.ErrorResult("Chỉ ADMIN mới có thể tạo thiết bị");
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
                return BaseResponse<DeviceDetailResponse>.ErrorResult("Không tìm thấy thiết bị");

            // Check if enough devices are available
            int totalCurrentlyAssigned = device.DeviceAssignments.Sum(da => da.AssignedQuantity);
            int totalNewRequested = batchRequest.Sum(r => r.Quantity);
            int availableQuantity = device.TotalQuantity - totalCurrentlyAssigned;

            if (availableQuantity < totalNewRequested)
                return BaseResponse<DeviceDetailResponse>.ErrorResult(
                    $"Không đủ thiết bị khả dụng. Yêu cầu: {totalNewRequested}, Có sẵn: {availableQuantity}");

            if (device.Status == DeviceStatus.MAINTENANCE)
                return BaseResponse<DeviceDetailResponse>.ErrorResult(
                    $"Thiết bị {device.DeviceName} đang trong chế độ bảo trì và không thể được lắp đặt");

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
                return BaseResponse<DeviceDetailResponse>.ErrorResult("Không tìm thấy một hoặc nhiều cổng");

            var deviceAssignmentRepo = _unitOfWork.GetRepositoryByEntity<GateDevice>();
            var now = GetLocalTime();
            var userId = await GetAdminRoleName();

            foreach (var gateInfo in gates)
            {
                var gate = gateInfo.Gate;
                if (gate.Status != GateStatus.ACTIVE)
                    return BaseResponse<DeviceDetailResponse>.ErrorResult($"Cổng {gate.GateName} không hoạt động");

                if (gateInfo.RoomInfo == null)
                    return BaseResponse<DeviceDetailResponse>.ErrorResult(
                        $"Cổng {gate.GateName} phải được gán cho một phòng trước khi thiết bị có thể được phân công");

                if (gateInfo.RoomInfo.Company == null)
                    return BaseResponse<DeviceDetailResponse>.ErrorResult(
                        $"Cổng {gate.GateName} phải thuộc về một vị trí công ty hợp lệ");

                // Get all requests for this gate
                var requestsForGate = batchRequest.Where(r => r.GateID == gate.Id).ToList();
                foreach (var request in requestsForGate)
                {
                    var gateAssignedDevices = gateInfo.DeviceAssignments.Sum(da => da.AssignedQuantity);
                    if (gateAssignedDevices + request.Quantity > gate.TotalQuantity)
                    {
                        return BaseResponse<DeviceDetailResponse>.ErrorResult(
                            $"Cổng {gate.GateName} không đủ dung lượng. Có sẵn: {gate.TotalQuantity - gateAssignedDevices}");
                    }

                    // Check for existing assignment to this gate
                    var existingAssignment = device.DeviceAssignments
                        .FirstOrDefault(da => da.GateID == gate.Id);

                    if (existingAssignment != null)
                    {
                        existingAssignment.AssignedQuantity += request.Quantity;
                        existingAssignment.LastUpdatedDate = now;
                        existingAssignment.LastUpdatedBy = userId;
                        existingAssignment.StartDate = request.StartDate;
                        existingAssignment.EndDate = request.EndDate;
                    }
                    else
                    {
                        var newAssignment = new GateDevice
                        {
                            DeviceID = device.Id,
                            GateID = request.GateID,
                            AssignedQuantity = request.Quantity,
                            StartDate = request.StartDate,
                            EndDate = request.EndDate,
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
                return BaseResponse<DeviceDetailResponse>.ErrorResult("Lỗi khi phân công thiết bị");

            await InvalidateCache(GetAllItemsCacheKey(), GetItemCacheKey(id));

            return BaseResponse<DeviceDetailResponse>.SuccessResult(
                null,
                $"Phân công thiết bị thành công. Tổng số đã phân công: {totalFinalAssigned}. Còn lại: {device.TotalQuantity - totalFinalAssigned}. Trạng thái: {device.Status}"
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in AssignToGateAsync for Device with ID {Id}", id);
            return BaseResponse<DeviceDetailResponse>.ErrorResult("Lỗi khi phân công thiết bị cho cổng");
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
                return BaseResponse<bool>.ErrorResult("Thiết bị không tìm thấy");

            if (device.DeviceAssignments.Any())
                return BaseResponse<bool>.ErrorResult("Không thể xóa thiết bị đã có các đơn vị được phân công");

            if (device.Status == DeviceStatus.INSTALLED)
                return BaseResponse<bool>.ErrorResult("Không thể xóa thiết bị đã được lắp đặt");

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
            return BaseResponse<bool>.ErrorResult("Lỗi khi xóa thiết bị");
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
    
    private async Task<ApplicationUser> GetAdminUser()
    {
        try
        {
            var adminRole = await _roleRepository.GetQueryable()
                .FirstOrDefaultAsync(r => r.RoleName == "ADMIN");

            if (adminRole == null)
            {
                _logger.LogError("Admin role not found");
                return null;
            }

            var adminUser = await _userRepository.GetQueryable()
                .FirstOrDefaultAsync(u => u.UserRoles.Any(ur => ur.RoleID == adminRole.Id));

            return adminUser;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting admin user");
            return null;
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

    protected override Expression<Func<Device, bool>> BuildSearchTermFilter(string searchTerm)
    {
        return d => EF.Functions.Like(d.DeviceName ?? "", $"%{searchTerm}%") ||
                    EF.Functions.Like(d.SerialNumber ?? "", $"%{searchTerm}%") ||
                    EF.Functions.Like(d.Manufacturer ?? "", $"%{searchTerm}%") ||
                    EF.Functions.Like(d.Model ?? "", $"%{searchTerm}%");
    }

    #endregion
}