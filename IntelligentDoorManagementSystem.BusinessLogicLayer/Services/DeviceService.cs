using System.Linq.Expressions;
using System.Security.Claims;
using AutoMapper;
using BusinessLogicLayer.Helpers;
using BusinessLogicLayer.Models.Requests.DeviceRequest;
using BusinessLogicLayer.Models.Responses.DeviceResponse;
using BusinessLogicLayer.ServiceContracts;
using DataAccessLayer.Entities;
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
    private readonly IValidator<AssignDeviceToCustomerRequest> _assignDeviceToCustomerValidator;
    private readonly IValidator<UnassignDeviceFromGateRequest> _unassignDeviceFromGateValidator;
    private readonly IValidator<UnassignDeviceFromCustomerRequest> _unassignDeviceFromCustomerValidator;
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
        IValidator<AssignDeviceToCustomerRequest> assignDeviceToCustomerValidator,
        IValidator<UnassignDeviceFromGateRequest> unassignDeviceFromGateValidator,
        IValidator<UnassignDeviceFromCustomerRequest> unassignDeviceFromCustomerValidator,
        IDistributedCache cache)
        : base(unitOfWork, mapper, logger, cache)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
        _httpContextAccessor = httpContextAccessor;
        _createOrUpdateDeviceValidator = createOrUpdateDeviceValidator;
        _assignDeviceValidator = assignDeviceValidator;
        _assignDeviceToCustomerValidator = assignDeviceToCustomerValidator;
        _unassignDeviceFromGateValidator = unassignDeviceFromGateValidator;
        _unassignDeviceFromCustomerValidator = unassignDeviceFromCustomerValidator;
        _gateRepository = _unitOfWork.GetRepositoryByEntity<Gate>();
        _roleRepository = _unitOfWork.GetRepositoryByEntity<Role>();
        _userRepository = _unitOfWork.GetRepositoryByEntity<ApplicationUser>();
    }

    public async Task<BaseResponse<List<DeviceAssignedByAdminResponse>>> GetDevicesAssignedToCustomerAsync()
    {
        try
        {
            if (!IsUserAdmin())
            {
                return BaseResponse<List<DeviceAssignedByAdminResponse>>.ErrorResult(
                    "Chỉ ADMIN mới có thể xem danh sách thiết bị được phân công");
            }

            var adminUser = await GetAdminUser();
            if (adminUser == null)
            {
                return BaseResponse<List<DeviceAssignedByAdminResponse>>.ErrorResult(
                    "Không tìm thấy người dùng ADMIN");
            }

            var devices = await _unitOfWork.GetRepositoryByEntity<Device>().GetQueryable()
                .Where(d => !d.IsDeleted &&
                            d.UserID != adminUser.Id && // Loại trừ các thiết bị của ADMIN
                            d.User.UserRoles.Any(ur => ur.Role.RoleName == "CUSTOMER")) // Chỉ lấy thiết bị của CUSTOMER
                .OrderByDescending(d => d.CreatedDate)
                .Select(d => new DeviceAssignedByAdminResponse
                {
                    DeviceId = d.Id,
                    DeviceName = d.DeviceName,
                    SerialNumber = d.SerialNumber,
                    Model = d.Model,
                    TotalQuantity = d.TotalQuantity,
                    CustomerInfo = new CustomerInfoResponse
                    {
                        UserId = d.User.Id,
                        PersonName = d.User.PersonName,
                        Email = d.User.Email,
                        OrganizationName = d.User.Organizations.FirstOrDefault().OrganizationName
                    }
                })
                .ToListAsync();

            return BaseResponse<List<DeviceAssignedByAdminResponse>>.SuccessResult(
                devices,
                $"Danh sách {devices.Count} thiết bị đã được phân công"
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi lấy danh sách thiết bị được phân công");
            return BaseResponse<List<DeviceAssignedByAdminResponse>>.ErrorResult(
                "Lỗi khi lấy danh sách thiết bị");
        }
    }

    public async Task<BaseResponse<List<CustomerDeviceResponse>>> GetCustomerDevicesAsync()
    {
        try
        {
            if (!IsUserCustomer())
            {
                return BaseResponse<List<CustomerDeviceResponse>>.ErrorResult(
                    "Chỉ khách hàng (CUSTOMER) mới có thể xem thông tin thiết bị");
            }

            var currentUserId = GetCurrentUserId();

            // Lấy tất cả thiết bị được phân phối cho customer này
            var deviceRepository = _unitOfWork.GetRepositoryByEntity<Device>();
            var devices = await deviceRepository.GetQueryable()
                .Where(d => d.UserID == currentUserId && !d.IsDeleted)
                .OrderByDescending(d => d.CreatedDate)
                .Select(d => new CustomerDeviceResponse
                {
                    Id = d.Id,
                    DeviceName = d.DeviceName,
                    SerialNumber = d.SerialNumber,
                    Manufacturer = d.Manufacturer,
                    Model = d.Model,
                    Status = d.Status,
                    ManufactureDate = d.ManufactureDate,
                    TotalQuantity = d.TotalQuantity,
                    AssignedQuantity = d.GateDevices.Sum(da => da.AssignedQuantity),
                    AvailableQuantity = d.TotalQuantity - d.GateDevices.Sum(da => da.AssignedQuantity),
                    GateAssignments = d.GateDevices
                        .Where(da => !da.IsDeleted)
                        .Select(da => new CustomerDeviceAssignmentResponse
                        {
                            GateId = da.Gate.Id,
                            GateName = da.Gate.GateName,
                            RoomNumber = da.Gate.RoomGates.FirstOrDefault(rg => !rg.IsDeleted).Room.RoomNumber,
                            Floor = da.Gate.RoomGates.FirstOrDefault(rg => !rg.IsDeleted).Room.Floor,
                            Location = da.Gate.RoomGates.FirstOrDefault(rg => !rg.IsDeleted).Room.Location.Address,
                            AssignedQuantity = da.AssignedQuantity,
                            StartDate = da.StartDate,
                            EndDate = da.EndDate
                        }).ToList()
                })
                .ToListAsync();

            // Lấy thông tin về giới hạn gói đăng ký
            var organization = await _unitOfWork.GetRepositoryByEntity<Organization>()
                .GetQueryable()
                .FirstOrDefaultAsync(o => o.UserID == currentUserId);

            if (organization == null)
            {
                return BaseResponse<List<CustomerDeviceResponse>>.SuccessResult(
                    devices,
                    "Danh sách thiết bị của bạn (không tìm thấy thông tin tổ chức)"
                );
            }

            var company = await _unitOfWork.GetRepositoryByEntity<Company>()
                .GetQueryable()
                .Where(c => c.OrganizationID == organization.Id)
                .Include(c => c.Orders)
                .FirstOrDefaultAsync();

            if (company == null)
            {
                return BaseResponse<List<CustomerDeviceResponse>>.SuccessResult(
                    devices,
                    "Danh sách thiết bị của bạn (không tìm thấy thông tin công ty)"
                );
            }

            // Lấy đơn hàng hoạt động
            var activeOrder = company.Orders
                .Where(o => o.OrderStatus == OrderStatus.COMPLETED && o.IsDeleted == false)
                .OrderByDescending(o => o.CreatedDate)
                .FirstOrDefault();

            if (activeOrder == null)
            {
                return BaseResponse<List<CustomerDeviceResponse>>.SuccessResult(
                    devices,
                    "Danh sách thiết bị của bạn (không có gói dịch vụ hoạt động)"
                );
            }

            // Tính tổng số thiết bị đã phân công
            var totalAssignedDevices = await GetTotalAssignedDevicesByCompanyForUser(company.Id, currentUserId);

            return BaseResponse<List<CustomerDeviceResponse>>.SuccessResult(
                devices,
                $"Danh sách thiết bị của bạn. Đã sử dụng {totalAssignedDevices}/{activeOrder.TotalDevices} thiết bị trong đơn hàng"
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi lấy danh sách thiết bị của khách hàng");
            return BaseResponse<List<CustomerDeviceResponse>>.ErrorResult("Lỗi khi lấy danh sách thiết bị");
        }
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
                            d.ManufactureDate,
                            d.TotalQuantity,
                            d.GateDevices.Sum(da => da.AssignedQuantity),
                            d.GateDevices.Select(da => new DeviceAssignmentResponse(
                                da.Gate.Id,
                                da.Gate.GateName,
                                da.Gate.RoomGates.SingleOrDefault().Room.RoomNumber,
                                da.Gate.RoomGates.SingleOrDefault().Room.Floor,
                                da.Gate.RoomGates.SingleOrDefault().Room.Location.Company.CompanyName,
                                da.Gate.RoomGates.SingleOrDefault().Room.Location.Company.Organization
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
            if (!IsUserAdmin() && !IsUserCustomer())
            {
                return BaseResponse<DeviceDetailResponse>.ErrorResult("Không có quyền truy cập thiết bị");
            }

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
                            d.ManufactureDate,
                            d.TotalQuantity,
                            d.GateDevices.Sum(da => da.AssignedQuantity),
                            d.GateDevices.Select(da => new DeviceAssignmentResponse(
                                da.Gate.Id,
                                da.Gate.GateName,
                                da.Gate.RoomGates.SingleOrDefault(rg => !rg.IsDeleted).Room.RoomNumber,
                                da.Gate.RoomGates.SingleOrDefault(rg => !rg.IsDeleted).Room.Floor,
                                da.Gate.RoomGates.SingleOrDefault(rg => !rg.IsDeleted).Room.Location.Company
                                    .CompanyName,
                                da.Gate.RoomGates.SingleOrDefault(rg => !rg.IsDeleted).Room.Location.Company
                                    .Organization
                                    .OrganizationName,
                                da.AssignedQuantity,
                                da.StartDate,
                                da.EndDate
                            )).ToList()
                        ))
                        .SingleOrDefaultAsync();

                    if (deviceFromDb == null)
                        return null;

                    // Nếu là CUSTOMER, kiểm tra quyền sở hữu thiết bị
                    if (IsUserCustomer() && !IsUserAdmin())
                    {
                        var currentUserId = GetCurrentUserId();
                        var device = await _repository.GetQueryable()
                            .FirstOrDefaultAsync(d => d.Id == id && d.UserID == currentUserId);

                        if (device == null)
                            return null;
                    }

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
            if (!IsUserCustomer())
            {
                return BaseResponse<List<GateDetailResponse>>.ErrorResult("Chỉ CUSTOMER mới có thể xem cổng hoạt động");
            }

            var currentUserId = GetCurrentUserId();

            // Chỉ lấy các cổng thuộc về tổ chức của Customer
            var activeGates = await _gateRepository.GetQueryable()
                .Where(g => !g.IsDeleted
                            && g.Status == GateStatus.ACTIVE
                            && g.RoomGates.Any(rg => !rg.IsDeleted &&
                                                     rg.Room.Location.Company.Organization.UserID == currentUserId))
                .OrderByDescending(g => g.CreatedDate)
                .Select(g => new GateDetailResponse(
                    g.Id,
                    g.GateName,
                    g.Status,
                    g.Model,
                    g.CreatedDate,
                    g.TotalQuantity,
                    g.GateDevices.Sum(gd => gd.AssignedQuantity),
                    g.RoomGates
                        .Where(rg => !rg.IsDeleted)
                        .Select(ga => new GateAssignmentResponse(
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
            .Where(d => d.GateDevices.Any(da =>
                da.Gate.RoomGates.Any(ga => ga.Room.Location.Company.Id == company.Id)))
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
            .Include(r => r.RoomGates)
            .Where(r => r.Location.Company.Id == company.Id)
            .ToListAsync();

        foreach (var room in rooms)
        {
            foreach (var gateAssignment in room.RoomGates)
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
                    .Include(r => r.RoomGates)
                    .Where(r => r.LocationID == location.Id)
                    .ToListAsync();

                var gateIds = rooms.SelectMany(r => r.RoomGates)
                    .Select(ga => ga.GateID)
                    .Distinct()
                    .ToList();

                foreach (var room in rooms)
                {
                    foreach (var gateAssignment in room.RoomGates.ToList())
                    {
                        await gateAssignmentRepo.DeleteAsync(gateAssignment.Id);
                        _logger.LogInformation("Deleted Gate Assignment {GateAssignmentId} for Room {RoomId}",
                            gateAssignment.Id, room.Id);
                    }
                }

                await _unitOfWork.SaveChangesAsync();

                var devices = await deviceRepo.GetQueryable()
                    .Where(d => d.GateDevices.Any(da => gateIds.Contains(da.GateID)))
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
            if (!IsUserAdmin())
            {
                return BaseListResponse<DeviceDetailResponse>.ErrorResult(
                    "Chỉ ADMIN mới có thể xem danh sách thiết bị");
            }

            var cacheKey = GetPagedCacheKey(pageIndex, pageSize, filter?.ToString(), orderBy, searchTerm);

            var pagedResult = await GetFromCacheOrDatabase<BaseListResponse<DeviceDetailResponse>>(
                cacheKey,
                async () =>
                {
                    var query = _repository.GetQueryable()
                        .Where(d => !d.IsDeleted);

                    var adminUser = await GetAdminUser();
                    if (adminUser != null)
                    {
                        query = query.Where(d => d.UserID == adminUser.Id);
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
                            d.ManufactureDate,
                            d.TotalQuantity,
                            d.GateDevices.Sum(da => da.AssignedQuantity),
                            d.GateDevices.Select(da => new DeviceAssignmentResponse(
                                da.Gate.Id,
                                da.Gate.GateName,
                                da.Gate.RoomGates.SingleOrDefault().Room.RoomNumber,
                                da.Gate.RoomGates.SingleOrDefault().Room.Floor,
                                da.Gate.RoomGates.SingleOrDefault().Room.Location.Company.CompanyName,
                                da.Gate.RoomGates.SingleOrDefault().Room.Location.Company.Organization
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
                .Include(d => d.GateDevices)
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

            int totalAssigned = device.GateDevices.Sum(da => da.AssignedQuantity);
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

    public async Task<BaseResponse<DeviceDetailResponse>> AssignDevicesToCustomerAsync(
        List<AssignDeviceToCustomerRequest> requests)
    {
        try
        {
            if (!IsUserAdmin())
            {
                return BaseResponse<DeviceDetailResponse>.ErrorResult(
                    "Chỉ ADMIN mới có thể phân công thiết bị cho khách hàng");
            }

            if (requests == null || !requests.Any())
            {
                return BaseResponse<DeviceDetailResponse>.ErrorResult(
                    "Danh sách thiết bị không được để trống");
            }

            var allErrors = new List<string>();

            foreach (var request in requests)
            {
                ValidationResult validationResult = await _assignDeviceToCustomerValidator.ValidateAsync(request);
                if (!validationResult.IsValid)
                {
                    var errors = validationResult.Errors.Select(e => e.ErrorMessage);
                    allErrors.AddRange(errors);
                }
            }

            if (allErrors.Any())
            {
                return BaseResponse<DeviceDetailResponse>.ErrorResult($"{string.Join("; ", allErrors)}");
            }

            var customerUserRepo = _unitOfWork.GetRepositoryByEntity<ApplicationUser>();
            var customerId = requests[0].CustomerId;

            var customerUser = await customerUserRepo.GetQueryable()
                .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
                .FirstOrDefaultAsync(u => u.Id == customerId);

            if (customerUser == null)
            {
                return BaseResponse<DeviceDetailResponse>.ErrorResult("Không tìm thấy người dùng");
            }

            if (!customerUser.UserRoles.Any(ur => ur.Role.RoleName == "CUSTOMER"))
            {
                return BaseResponse<DeviceDetailResponse>.ErrorResult(
                    "Người dùng này không phải khách hàng (CUSTOMER)");
            }

            var activeOrder = await GetActiveOrderForCustomer(customerUser.Id);
            if (!activeOrder.Success)
            {
                return BaseResponse<DeviceDetailResponse>.ErrorResult(activeOrder.Message);
            }

            var currentAssignedDevices = await GetTotalAssignedDevicesForCustomer(customerUser.Id);
            var requestedTotalDevices = requests.Sum(r => r.Quantity);

            if (currentAssignedDevices + requestedTotalDevices > activeOrder.Data.TotalDevices)
            {
                return BaseResponse<DeviceDetailResponse>.ErrorResult(
                    $"Vượt quá giới hạn thiết bị của đơn hàng. Đã sử dụng: {currentAssignedDevices}, " +
                    $"Yêu cầu thêm: {requestedTotalDevices}, Giới hạn: {activeOrder.Data.TotalDevices}");
            }

            var deviceRepo = _unitOfWork.GetRepositoryByEntity<Device>();
            var now = GetLocalTime();
            var adminRoleName = await GetAdminRoleName();

            var assignmentResults = new List<string>();
            List<Device> devicesToAssign = new List<Device>();

            await _unitOfWork.ExecuteInTransactionAsync(async () =>
            {
                foreach (var request in requests)
                {
                    var device = await deviceRepo.GetQueryable()
                        .FirstOrDefaultAsync(d => d.Id == request.DeviceId);

                    if (device == null)
                    {
                        throw new Exception($"Không tìm thấy thiết bị với ID {request.DeviceId}");
                    }

                    if (device.TotalQuantity < request.Quantity)
                    {
                        throw new Exception($"Thiết bị {device.DeviceName} không đủ số lượng. " +
                                            $"Có sẵn: {device.TotalQuantity}, Yêu cầu: {request.Quantity}");
                    }

                    var newDevice = new Device
                    {
                        UserID = customerUser.Id,
                        DeviceName = device.DeviceName,
                        SerialNumber = $"{device.SerialNumber}-C{customerUser.Id.ToString().Substring(0, 4)}",
                        Manufacturer = device.Manufacturer,
                        Model = device.Model,
                        ManufactureDate = device.ManufactureDate,
                        Status = DeviceStatus.AVAILABLE,
                        TotalQuantity = request.Quantity,
                        CreatedBy = adminRoleName,
                        CreatedDate = now,
                        Code = GenerateCode(typeof(Device).Name.ToUpper()),
                        GateDevices = new List<GateDevice>()
                    };

                    device.TotalQuantity -= request.Quantity;
                    device.LastUpdatedDate = now;
                    device.LastUpdatedBy = adminRoleName;

                    await deviceRepo.AddAsync(newDevice);
                    await deviceRepo.UpdateAsync(device);

                    devicesToAssign.Add(newDevice);
                    assignmentResults.Add($"Đã gán {request.Quantity} thiết bị {device.DeviceName}");
                }

                var userDeviceRepo = _unitOfWork.GetRepositoryByEntity<UserDevice>();
                foreach (var device in devicesToAssign)
                {
                    var userDevice = new UserDevice
                    {
                        UserID = customerUser.Id,
                        DeviceID = device.Id,
                        AssignedQuantity = device.TotalQuantity,
                        AssignmentDate = now,
                        CreatedBy = adminRoleName,
                        CreatedDate = now
                    };
                    await userDeviceRepo.AddAsync(userDevice);
                }

                await _unitOfWork.SaveChangesAsync();
            });

            await InvalidateAllDeviceCache();

            return BaseResponse<DeviceDetailResponse>.SuccessResult(
                null,
                $"Đã phân công thiết bị cho khách hàng {customerUser.PersonName}. " +
                string.Join(". ", assignmentResults)
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi phân công thiết bị cho khách hàng");
            return BaseResponse<DeviceDetailResponse>.ErrorResult("Lỗi khi phân công thiết bị: " + ex.Message);
        }
    }

    public async Task<BaseResponse<DeviceDetailResponse>> AssignBatchToGateAsync(
        Guid id,
        List<AssignDeviceBatchRequest> batchRequest)
    {
        try
        {
            if (!IsUserCustomer())
            {
                return BaseResponse<DeviceDetailResponse>.ErrorResult(
                    "Chỉ khách hàng (CUSTOMER) mới có thể phân công thiết bị");
            }

            if (batchRequest == null || !batchRequest.Any())
                return BaseResponse<DeviceDetailResponse>.ErrorResult("Danh sách phân công không được để trống");

            var allErrors = new List<string>();
            foreach (var singleRequest in batchRequest)
            {
                ValidationResult validationResult = await _assignDeviceValidator.ValidateAsync(singleRequest);
                if (!validationResult.IsValid)
                {
                    var errors = validationResult.Errors.Select(e => e.ErrorMessage);
                    allErrors.AddRange(errors);
                }
            }

            if (allErrors.Any())
            {
                return BaseResponse<DeviceDetailResponse>.ErrorResult($"{string.Join("; ", allErrors)}");
            }

            var currentUserId = GetCurrentUserId();
            var userPersonName = await GetUserPersonName(currentUserId.ToString());

            // Lấy thông tin tổ chức và công ty của người dùng hiện tại
            var organization = await _unitOfWork.GetRepositoryByEntity<Organization>()
                .GetQueryable()
                .FirstOrDefaultAsync(o => o.UserID == currentUserId);

            if (organization == null)
            {
                return BaseResponse<DeviceDetailResponse>.ErrorResult("Không tìm thấy thông tin tổ chức của bạn");
            }

            var company = await _unitOfWork.GetRepositoryByEntity<Company>()
                .GetQueryable()
                .FirstOrDefaultAsync(c => c.OrganizationID == organization.Id);

            if (company == null)
            {
                return BaseResponse<DeviceDetailResponse>.ErrorResult("Không tìm thấy thông tin công ty");
            }

            // Log để kiểm tra số lượng thiết bị hiện tại
            var totalAssignedDevices = await GetTotalAssignedDevicesByCompanyForUser(company.Id, currentUserId);
            _logger.LogInformation("Total assigned devices: {TotalAssignedDevices}", totalAssignedDevices);

            var subscriptionLimits =
                await CheckSubscriptionDeviceLimit(currentUserId, batchRequest.Sum(r => r.Quantity));
            if (!subscriptionLimits.Success)
            {
                return BaseResponse<DeviceDetailResponse>.ErrorResult(subscriptionLimits.Message);
            }

            var device = await _repository.GetQueryable()
                .Include(d => d.GateDevices)
                .FirstOrDefaultAsync(d => d.Id == id && !d.IsDeleted && d.UserID == currentUserId);

            if (device == null)
                return BaseResponse<DeviceDetailResponse>.ErrorResult(
                    "Không tìm thấy thiết bị hoặc thiết bị không thuộc về bạn");

            int totalCurrentlyAssigned = device.GateDevices
                .Where(da => !da.IsDeleted)
                .Sum(da => da.AssignedQuantity);
            int totalNewRequested = batchRequest.Sum(r => r.Quantity);
            int availableQuantity = device.TotalQuantity - totalCurrentlyAssigned;

            if (availableQuantity < totalNewRequested)
                return BaseResponse<DeviceDetailResponse>.ErrorResult(
                    $"Không đủ thiết bị khả dụng. Yêu cầu: {totalNewRequested}, Có sẵn: {availableQuantity}");

            if (device.Status == DeviceStatus.MAINTENANCE || device.Status == DeviceStatus.INACTIVE)
                return BaseResponse<DeviceDetailResponse>.ErrorResult(
                    $"Thiết bị {device.DeviceName} đang ở trạng thái {device.Status} và không thể được lắp đặt");

            // Kiểm tra cổng
            var gateIds = batchRequest.Select(r => r.GateID).Distinct().ToList();
            var gates = await _gateRepository.GetQueryable()
                .Where(g => gateIds.Contains(g.Id) && !g.IsDeleted)
                .Select(g => new
                {
                    Gate = g,
                    RoomInfo = g.RoomGates
                        .Where(ga => !ga.IsDeleted)
                        .Select(ga => new
                        {
                            Room = ga.Room,
                            Company = ga.Room.Location.Company,
                            Organization = ga.Room.Location.Company.Organization
                        })
                        .FirstOrDefault(),
                    GateDevices = g.GateDevices
                        .Where(da => !da.IsDeleted)
                })
                .ToListAsync();

            if (gates.Count != gateIds.Count)
                return BaseResponse<DeviceDetailResponse>.ErrorResult("Không tìm thấy một hoặc nhiều cổng");

            // Kiểm tra quyền sở hữu cổng
            foreach (var gateInfo in gates)
            {
                if (gateInfo.RoomInfo?.Organization?.UserID != currentUserId)
                {
                    return BaseResponse<DeviceDetailResponse>.ErrorResult(
                        $"Cổng {gateInfo.Gate.GateName} không thuộc về tổ chức của bạn hoặc chưa được phân công cho phòng");
                }
            }

            var deviceAssignmentRepo = _unitOfWork.GetRepositoryByEntity<GateDevice>();
            var now = GetLocalTime();

            // Thực hiện phân công trong một transaction
            await _unitOfWork.ExecuteInTransactionAsync(async () =>
            {
                foreach (var gateInfo in gates)
                {
                    var gate = gateInfo.Gate;
                    if (gate.Status != GateStatus.ACTIVE)
                        throw new Exception($"Cổng {gate.GateName} không hoạt động");

                    if (gateInfo.RoomInfo == null)
                        throw new Exception(
                            $"Cổng {gate.GateName} phải được gán cho một phòng trước khi thiết bị có thể được phân công");

                    var requestsForGate = batchRequest.Where(r => r.GateID == gate.Id).ToList();
                    foreach (var request in requestsForGate)
                    {
                        var existingAssignments = gateInfo.GateDevices.Sum(da => da.AssignedQuantity);
                        if (existingAssignments + request.Quantity > gate.TotalQuantity)
                        {
                            throw new Exception($"Cổng {gate.GateName} không đủ dung lượng. " +
                                                $"Có sẵn: {gate.TotalQuantity - existingAssignments}, " +
                                                $"Yêu cầu: {request.Quantity}");
                        }

                        var existingAssignment = device.GateDevices
                            .FirstOrDefault(da => da.GateID == gate.Id && !da.IsDeleted);

                        if (existingAssignment != null)
                        {
                            existingAssignment.AssignedQuantity += request.Quantity;
                            existingAssignment.LastUpdatedDate = now;
                            existingAssignment.LastUpdatedBy = userPersonName;
                            existingAssignment.StartDate = request.StartDate;
                            existingAssignment.EndDate = request.EndDate;
                            await deviceAssignmentRepo.UpdateAsync(existingAssignment);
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
                                InstalledBy = userPersonName,
                                CreatedBy = userPersonName,
                                CreatedDate = now
                            };
                            await deviceAssignmentRepo.AddAsync(newAssignment);
                        }
                    }
                }

                await _unitOfWork.SaveChangesAsync();

                device = await _repository.GetQueryable()
                    .Include(d => d.GateDevices.Where(gd => !gd.IsDeleted))
                    .FirstOrDefaultAsync(d => d.Id == id && !d.IsDeleted);

                int totalCurrentlyAssignedAfter = device.GateDevices
                    .Where(da => !da.IsDeleted)
                    .Sum(da => da.AssignedQuantity);

                device.Status = totalCurrentlyAssignedAfter >= device.TotalQuantity
                    ? DeviceStatus.INSTALLED
                    : DeviceStatus.AVAILABLE;

                device.LastUpdatedDate = now;
                device.LastUpdatedBy = userPersonName;

                await _repository.UpdateAsync(device);

                await _unitOfWork.SaveChangesAsync();
            });

            await InvalidateCache(GetAllItemsCacheKey(), GetItemCacheKey(id));

            return BaseResponse<DeviceDetailResponse>.SuccessResult(
                null,
                $"Phân công thiết bị thành công. Tổng số đã phân công: {totalCurrentlyAssigned + totalNewRequested}. " +
                $"Còn lại: {Math.Max(0, device.TotalQuantity - (totalCurrentlyAssigned + totalNewRequested))}."
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi phân công thiết bị cho cổng với ID {Id}", id);
            return BaseResponse<DeviceDetailResponse>.ErrorResult("Lỗi khi phân công thiết bị cho cổng: " + ex.Message);
        }
    }

    public async Task<BaseResponse<UnassignDeviceFromGateResponse>> UnassignDeviceFromGateAsync(
        UnassignDeviceFromGateRequest request)
    {
        try
        {
            if (!IsUserCustomer())
            {
                return BaseResponse<UnassignDeviceFromGateResponse>.ErrorResult(
                    "Chỉ khách hàng (CUSTOMER) mới có thể gỡ bỏ thiết bị khỏi cổng");
            }

            if (request == null)
                throw new ArgumentNullException(nameof(request));

            ValidationResult validationResult =
                await _unassignDeviceFromGateValidator.ValidateAsync(request);
            if (!validationResult.IsValid)
            {
                string errors = string.Join(", ",
                    validationResult.Errors.Select(temp => temp.ErrorMessage));
                throw new ArgumentException(errors);
            }

            var currentUserId = GetCurrentUserId();
            var userPersonName = await GetUserPersonName(currentUserId.ToString());

            var device = await _repository.GetQueryable()
                .Include(d => d.GateDevices)
                .FirstOrDefaultAsync(d => d.Id == request.DeviceId && !d.IsDeleted && d.UserID == currentUserId);

            if (device == null)
            {
                return BaseResponse<UnassignDeviceFromGateResponse>.ErrorResult(
                    "Không tìm thấy thiết bị hoặc thiết bị không thuộc về bạn");
            }

            // Tìm gate assignment hiện tại
            var deviceAssignment = device.GateDevices
                .FirstOrDefault(da => da.GateID == request.GateId && !da.IsDeleted);

            if (deviceAssignment == null)
            {
                return BaseResponse<UnassignDeviceFromGateResponse>.ErrorResult(
                    "Thiết bị này chưa được phân công cho cổng này");
            }

            if (deviceAssignment.AssignedQuantity < request.Quantity)
            {
                return BaseResponse<UnassignDeviceFromGateResponse>.ErrorResult(
                    $"Số lượng cần gỡ bỏ ({request.Quantity}) vượt quá số lượng đã phân công ({deviceAssignment.AssignedQuantity})");
            }

            var gate = await _gateRepository.GetQueryable()
                .FirstOrDefaultAsync(g => g.Id == request.GateId && !g.IsDeleted &&
                                          g.RoomGates.Any(rg => !rg.IsDeleted &&
                                                                rg.Room.Location.Company.Organization.UserID ==
                                                                currentUserId));

            if (gate == null)
            {
                return BaseResponse<UnassignDeviceFromGateResponse>.ErrorResult(
                    "Không tìm thấy cổng hoặc cổng không thuộc về tổ chức của bạn");
            }

            var deviceAssignmentRepo = _unitOfWork.GetRepositoryByEntity<GateDevice>();
            var now = GetLocalTime();

            // Store original and calculate remaining quantities
            int originalAssignedQuantity = deviceAssignment.AssignedQuantity;
            int remainingQuantity = originalAssignedQuantity - request.Quantity;

            await _unitOfWork.ExecuteInTransactionAsync(async () =>
            {
                if (deviceAssignment.AssignedQuantity == request.Quantity)
                {
                    deviceAssignment.IsDeleted = true;
                    deviceAssignment.LastUpdatedDate = now;
                    deviceAssignment.LastUpdatedBy = userPersonName;
                    await deviceAssignmentRepo.UpdateAsync(deviceAssignment);
                }
                else
                {
                    deviceAssignment.AssignedQuantity -= request.Quantity;
                    deviceAssignment.LastUpdatedDate = now;
                    deviceAssignment.LastUpdatedBy = userPersonName;
                    await deviceAssignmentRepo.UpdateAsync(deviceAssignment);
                }

                int totalAssigned = device.GateDevices
                    .Where(da => !da.IsDeleted)
                    .Sum(da => da.AssignedQuantity) - request.Quantity;

                device.Status = totalAssigned == 0
                    ? DeviceStatus.AVAILABLE
                    : (totalAssigned == device.TotalQuantity ? DeviceStatus.INSTALLED : DeviceStatus.AVAILABLE);

                device.LastUpdatedDate = now;
                device.LastUpdatedBy = userPersonName;
                await _repository.UpdateAsync(device);

                await _unitOfWork.SaveChangesAsync();
            });

            await InvalidateCache(GetAllItemsCacheKey(), GetItemCacheKey(request.DeviceId));

            return BaseResponse<UnassignDeviceFromGateResponse>.SuccessResult(
                null,
                $"Đã gỡ bỏ {request.Quantity} thiết bị khỏi cổng thành công"
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi gỡ bỏ thiết bị {DeviceId} khỏi cổng {GateId}", request.DeviceId,
                request.GateId);
            return BaseResponse<UnassignDeviceFromGateResponse>.ErrorResult("Lỗi khi gỡ bỏ thiết bị: " + ex.Message);
        }
    }

    public async Task<BaseResponse<UnassignDeviceFromCustomerResponse>> UnassignDeviceFromCustomerAsync(
        UnassignDeviceFromCustomerRequest request)
    {
        try
        {
            if (!IsUserAdmin())
            {
                return BaseResponse<UnassignDeviceFromCustomerResponse>.ErrorResult(
                    "Chỉ ADMIN mới có thể gỡ bỏ thiết bị khỏi khách hàng");
            }

            if (request == null)
                throw new ArgumentNullException(nameof(request));

            ValidationResult validationResult =
                await _unassignDeviceFromCustomerValidator.ValidateAsync(request);
            if (!validationResult.IsValid)
            {
                string errors = string.Join(", ",
                    validationResult.Errors.Select(temp => temp.ErrorMessage));
                throw new ArgumentException(errors);
            }

            var customerUser = await _userRepository.GetQueryable()
                .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
                .FirstOrDefaultAsync(u => u.Id == request.UserID);

            if (customerUser == null)
            {
                return BaseResponse<UnassignDeviceFromCustomerResponse>.ErrorResult("Không tìm thấy người dùng");
            }

            if (!customerUser.UserRoles.Any(ur => ur.Role.RoleName == "CUSTOMER"))
            {
                return BaseResponse<UnassignDeviceFromCustomerResponse>.ErrorResult(
                    "Người dùng này không phải khách hàng (CUSTOMER)");
            }

            var device = await _repository.GetQueryable()
                .Include(d => d.GateDevices)
                .Include(d => d.User)
                .FirstOrDefaultAsync(d => d.Id == request.DeviceId && !d.IsDeleted && d.UserID == request.UserID);

            if (device == null)
            {
                return BaseResponse<UnassignDeviceFromCustomerResponse>.ErrorResult("Không tìm thấy thiết bị");
            }

            if (device.GateDevices.Any(gd => !gd.IsDeleted))
            {
                return BaseResponse<UnassignDeviceFromCustomerResponse>.ErrorResult(
                    "Không thể gỡ bỏ thiết bị đang được phân công cho cổng. Vui lòng gỡ bỏ khỏi các cổng trước");
            }

            if (device.TotalQuantity < request.Quantity)
            {
                return BaseResponse<UnassignDeviceFromCustomerResponse>.ErrorResult(
                    $"Số lượng cần gỡ bỏ ({request.Quantity}) vượt quá số lượng thiết bị ({device.TotalQuantity})");
            }

            var originalSerialNumber = device.SerialNumber;
            if (originalSerialNumber.Contains("-C"))
            {
                originalSerialNumber = originalSerialNumber.Substring(0, originalSerialNumber.IndexOf("-C"));
            }

            var adminUser = await GetAdminUser();
            var originalDevice = await _repository.GetQueryable()
                .FirstOrDefaultAsync(d =>
                    d.SerialNumber == originalSerialNumber && d.UserID == adminUser.Id && !d.IsDeleted);

            if (originalDevice == null)
            {
                originalDevice = new Device
                {
                    UserID = adminUser.Id,
                    DeviceName = device.DeviceName,
                    SerialNumber = originalSerialNumber,
                    Manufacturer = device.Manufacturer,
                    Model = device.Model,
                    ManufactureDate = device.ManufactureDate,
                    Status = DeviceStatus.AVAILABLE,
                    TotalQuantity = 0,
                    CreatedBy = await GetAdminRoleName(),
                    CreatedDate = GetLocalTime(),
                    Code = GenerateCode(typeof(Device).Name.ToUpper()),
                    GateDevices = new List<GateDevice>()
                };
                await _repository.AddAsync(originalDevice);
            }

            var now = GetLocalTime();
            var adminRoleName = await GetAdminRoleName();
            var userDeviceRepo = _unitOfWork.GetRepositoryByEntity<UserDevice>();

            // Calculate the remaining quantity
            int originalQuantity = device.TotalQuantity;
            int remainingQuantity = originalQuantity - request.Quantity;

            await _unitOfWork.ExecuteInTransactionAsync(async () =>
            {
                if (device.TotalQuantity == request.Quantity)
                {
                    device.IsDeleted = true;
                    device.LastUpdatedDate = now;
                    device.LastUpdatedBy = adminRoleName;
                    await _repository.UpdateAsync(device);

                    var userDevices = await userDeviceRepo.GetQueryable()
                        .Where(ud => ud.DeviceID == device.Id && !ud.IsDeleted)
                        .ToListAsync();

                    foreach (var userDevice in userDevices)
                    {
                        userDevice.IsDeleted = true;
                        userDevice.LastUpdatedDate = now;
                        userDevice.LastUpdatedBy = adminRoleName;
                        await userDeviceRepo.UpdateAsync(userDevice);
                    }
                }
                else
                {
                    // Giảm số lượng thiết bị của khách hàng
                    device.TotalQuantity -= request.Quantity;
                    device.LastUpdatedDate = now;
                    device.LastUpdatedBy = adminRoleName;
                    await _repository.UpdateAsync(device);

                    var userDevice = await userDeviceRepo.GetQueryable()
                        .FirstOrDefaultAsync(ud => ud.DeviceID == device.Id && !ud.IsDeleted);

                    if (userDevice != null)
                    {
                        userDevice.AssignedQuantity = device.TotalQuantity;
                        userDevice.LastUpdatedDate = now;
                        userDevice.LastUpdatedBy = adminRoleName;
                        await userDeviceRepo.UpdateAsync(userDevice);
                    }
                }

                originalDevice.TotalQuantity += request.Quantity;
                originalDevice.LastUpdatedDate = now;
                originalDevice.LastUpdatedBy = adminRoleName;
                await _repository.UpdateAsync(originalDevice);

                await _unitOfWork.SaveChangesAsync();
            });

            await InvalidateAllDeviceCache();

            var customerName = device.User?.PersonName ?? "khách hàng";

            return BaseResponse<UnassignDeviceFromCustomerResponse>.SuccessResult(
                null,
                $"Đã gỡ bỏ {request.Quantity} thiết bị khỏi {customerName} thành công và trả về cho hệ thống"
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi gỡ bỏ thiết bị {DeviceId} khỏi khách hàng {CustomerId}", request.DeviceId,
                request.UserID);
            return BaseResponse<UnassignDeviceFromCustomerResponse>.ErrorResult("Lỗi khi gỡ bỏ thiết bị: " +
                ex.Message);
        }
    }

    public override async Task<BaseResponse<bool>> DeleteAsync(Guid id)
    {
        try
        {
            var device = await _repository.GetQueryable()
                .Include(d => d.GateDevices)
                .FirstOrDefaultAsync(d => d.Id == id);

            if (device == null)
                return BaseResponse<bool>.ErrorResult("Thiết bị không tìm thấy");

            if (device.GateDevices.Any())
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

    protected override Expression<Func<Device, bool>> BuildSearchTermFilter(string searchTerm)
    {
        return d => EF.Functions.Like(d.DeviceName ?? "", $"%{searchTerm}%") ||
                    EF.Functions.Like(d.SerialNumber ?? "", $"%{searchTerm}%") ||
                    EF.Functions.Like(d.Manufacturer ?? "", $"%{searchTerm}%") ||
                    EF.Functions.Like(d.Model ?? "", $"%{searchTerm}%");
    }

    // Hàm kiểm tra giới hạn thiết bị theo gói đăng ký
    private async Task<(bool Success, string Message)> CheckSubscriptionDeviceLimit(Guid userId, int requestedDevices)
    {
        try
        {
            var organizationRepository = _unitOfWork.GetRepositoryByEntity<Organization>();
            var organization = await organizationRepository.GetQueryable()
                .FirstOrDefaultAsync(o => o.UserID == userId);

            if (organization == null)
            {
                return (false, "Không tìm thấy thông tin tổ chức của bạn");
            }

            var companyRepository = _unitOfWork.GetRepositoryByEntity<Company>();
            var company = await companyRepository.GetQueryable()
                .Where(c => c.OrganizationID == organization.Id)
                .Include(c => c.Orders)
                .FirstOrDefaultAsync();

            if (company == null)
            {
                return (false, "Không tìm thấy thông tin công ty");
            }

            var activeOrder = company.Orders
                .Where(o => o.OrderStatus == OrderStatus.COMPLETED && o.IsDeleted == false)
                .OrderByDescending(o => o.CreatedDate)
                .FirstOrDefault();

            if (activeOrder == null)
            {
                return (false, "Công ty chưa có gói dịch vụ hoạt động!");
            }

            var totalAssignedDevices = await GetTotalAssignedDevicesByCompanyForUser(company.Id, userId);
            _logger.LogInformation(
                "CheckSubscriptionDeviceLimit: CompanyId={CompanyId}, UserId={UserId}, TotalAssignedDevices={TotalAssignedDevices}, RequestedDevices={RequestedDevices}, Limit={Limit}",
                company.Id, userId, totalAssignedDevices, requestedDevices, activeOrder.TotalDevices);

            // Xem cả phương thức tính thiết bị khác dành cho khách hàng
            var deviceCount = await GetTotalAssignedDevicesForCustomer(userId);
            _logger.LogInformation("Total assigned devices for customer directly: {DeviceCount}", deviceCount);

            if (totalAssignedDevices + requestedDevices > activeOrder.TotalDevices)
            {
                return (false,
                    $"Vượt quá giới hạn thiết bị của đơn hàng. Đã sử dụng: {totalAssignedDevices}, Yêu cầu thêm: {requestedDevices}, Giới hạn: {activeOrder.TotalDevices}");
            }

            return (true, "OK");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi kiểm tra giới hạn thiết bị theo đơn hàng");
            return (false, "Lỗi khi kiểm tra giới hạn thiết bị");
        }
    }

    private async Task<BaseResponse<Subscription>> GetActiveSubscriptionForCustomer(Guid customerId)
    {
        var companyRepo = _unitOfWork.GetRepositoryByEntity<Company>();
        var company = await companyRepo.GetQueryable()
            .Where(c => c.Organization.UserID == customerId)
            .Include(c => c.Orders)
            .ThenInclude(o => o.OrderSubscriptions)
            .ThenInclude(os => os.Subscription)
            .FirstOrDefaultAsync();

        if (company == null)
        {
            return BaseResponse<Subscription>.ErrorResult("Không tìm thấy thông tin công ty");
        }

        var activeOrder = company.Orders
            .Where(o => o.OrderStatus == OrderStatus.COMPLETED && o.IsDeleted == false)
            .OrderByDescending(o => o.CreatedDate)
            .FirstOrDefault();

        if (activeOrder == null)
        {
            return BaseResponse<Subscription>.ErrorResult("Không có gói dịch vụ hoạt động");
        }

        var subscription = activeOrder.OrderSubscriptions?.FirstOrDefault()?.Subscription;
        if (subscription == null)
        {
            return BaseResponse<Subscription>.ErrorResult("Không tìm thấy thông tin gói dịch vụ");
        }

        return BaseResponse<Subscription>.SuccessResult(subscription);
    }

    private async Task<int> GetTotalAssignedDevicesForCustomer(Guid customerId)
    {
        var deviceRepo = _unitOfWork.GetRepositoryByEntity<Device>();

        var totalQuantity = await deviceRepo.GetQueryable()
            .AsNoTracking()
            .Where(d => d.UserID == customerId && !d.IsDeleted)
            .SumAsync(d => d.TotalQuantity);

        return totalQuantity;
    }

    // Hàm lấy tổng số thiết bị đã phân công cho một công ty với kiểm tra quyền sở hữu
    private async Task<int> GetTotalAssignedDevicesByCompanyForUser(Guid companyId, Guid userId)
    {
        try
        {
            var companyRepository = _unitOfWork.GetRepositoryByEntity<Company>();
            var isCompanyOwnedByUser = await companyRepository.GetQueryable()
                .AnyAsync(c => c.Id == companyId && c.Organization.UserID == userId);

            if (!isCompanyOwnedByUser)
            {
                _logger.LogWarning("Người dùng {UserId} không có quyền truy cập vào công ty {CompanyId}", userId,
                    companyId);
                throw new UnauthorizedAccessException("Không có quyền truy cập vào công ty này");
            }

            var roomRepository = _unitOfWork.GetRepositoryByEntity<Room>();
            var roomIds = await roomRepository.GetQueryable()
                .Where(r => r.Location.CompanyID == companyId && !r.IsDeleted)
                .Select(r => r.Id)
                .ToListAsync();

            if (!roomIds.Any())
            {
                return 0;
            }

            var roomGateRepository = _unitOfWork.GetRepositoryByEntity<RoomGate>();
            var gateIds = await roomGateRepository.GetQueryable()
                .Where(rg => roomIds.Contains(rg.RoomID) && !rg.IsDeleted)
                .Select(rg => rg.GateID)
                .ToListAsync();

            if (!gateIds.Any())
            {
                return 0;
            }

            var gateDeviceRepository = _unitOfWork.GetRepositoryByEntity<GateDevice>();
            var totalDevices = await gateDeviceRepository.GetQueryable()
                .Where(gd => gateIds.Contains(gd.GateID) && !gd.IsDeleted)
                .SumAsync(gd => gd.AssignedQuantity);

            return totalDevices;
        }
        catch (UnauthorizedAccessException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi tính tổng số thiết bị đã phân công cho công ty {CompanyId}", companyId);
            return 0;
        }
    }

    private async Task<BaseResponse<Order>> GetActiveOrderForCustomer(Guid customerId)
    {
        var companyRepo = _unitOfWork.GetRepositoryByEntity<Company>();
        var company = await companyRepo.GetQueryable()
            .Where(c => c.Organization.UserID == customerId)
            .Include(c => c.Orders)
            .FirstOrDefaultAsync();

        if (company == null)
        {
            return BaseResponse<Order>.ErrorResult("Không tìm thấy thông tin công ty");
        }

        var activeOrder = company.Orders
            .Where(o => o.OrderStatus == OrderStatus.COMPLETED && o.IsDeleted == false)
            .OrderByDescending(o => o.CreatedDate)
            .FirstOrDefault();

        if (activeOrder == null)
        {
            return BaseResponse<Order>.ErrorResult("Không có đơn hàng hoạt động");
        }

        return BaseResponse<Order>.SuccessResult(activeOrder);
    }

    #endregion
}