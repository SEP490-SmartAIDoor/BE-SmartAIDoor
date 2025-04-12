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
                    CompanyId = d.CompanyID,
                    TotalAssigned = d.UserDevices.Where(ud => !ud.IsDeleted).Sum(ud => ud.AssignedQuantity),
                    CustomerInfo = new CustomerInfoResponse
                    {
                        UserId = d.User.Id,
                        PersonName = d.User.PersonName,
                        Email = d.User.Email,
                        OrganizationName = d.User.Organizations.FirstOrDefault().OrganizationName
                    },
                    // Lấy thông tin ngày lắp đặt từ GateDevice
                    InstallationDates = d.GateDevices
                        .Where(gd => !gd.IsDeleted)
                        .Select(gd => new InstallationInfo
                        {
                            StartDate = gd.StartDate,
                            GateId = gd.Gate.Id,
                            GateName = gd.Gate.GateName
                        })
                        .ToList()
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
                    AssignedQuantity = d.GateDevices.Where(da => !da.IsDeleted).Sum(da => da.AssignedQuantity),
                    AvailableQuantity = d.TotalQuantity -
                                        d.GateDevices.Where(da => !da.IsDeleted).Sum(da => da.AssignedQuantity),
                    CompanyId = d.CompanyID,
                    CompanyName = d.Company.CompanyName,
                    OrganizationId = d.Company.OrganizationID,
                    OrganizationName = d.Company.Organization.OrganizationName,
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
                                da.Gate.Model,
                                da.Gate.RoomGates.SingleOrDefault(rg => !rg.IsDeleted).Room.RoomNumber,
                                da.Gate.RoomGates.SingleOrDefault(rg => !rg.IsDeleted).Room.Floor,
                                da.Gate.RoomGates.SingleOrDefault(rg => !rg.IsDeleted).Room.Location.CompanyID,
                                da.Gate.RoomGates.SingleOrDefault(rg => !rg.IsDeleted).Room.Location.Company
                                    .CompanyName,
                                da.Gate.RoomGates.SingleOrDefault(rg => !rg.IsDeleted).Room.Location.Company
                                    .OrganizationID,
                                da.Gate.RoomGates.SingleOrDefault(rg => !rg.IsDeleted).Room.Location.Company
                                    .Organization.OrganizationName,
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
                            d.UserDevices.Where(ud => !ud.IsDeleted).Sum(ud => ud.AssignedQuantity) +
                            d.GateDevices.Where(gd => !gd.IsDeleted).Sum(gd => gd.AssignedQuantity),
                            d.GateDevices.Select(da => new DeviceAssignmentResponse(
                                da.Gate.Id,
                                da.Gate.GateName,
                                da.Gate.Model,
                                da.Gate.RoomGates.SingleOrDefault(rg => !rg.IsDeleted).Room.RoomNumber,
                                da.Gate.RoomGates.SingleOrDefault(rg => !rg.IsDeleted).Room.Floor,
                                da.Gate.RoomGates.SingleOrDefault(rg => !rg.IsDeleted).Room.Location.CompanyID,
                                da.Gate.RoomGates.SingleOrDefault(rg => !rg.IsDeleted).Room.Location.Company
                                    .CompanyName,
                                da.Gate.RoomGates.SingleOrDefault(rg => !rg.IsDeleted).Room.Location.Company
                                    .OrganizationID,
                                da.Gate.RoomGates.SingleOrDefault(rg => !rg.IsDeleted).Room.Location.Company
                                    .Organization.OrganizationName,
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

    public async Task<BaseResponse<List<CustomerSubscriptionInfo>>> GetCustomersWithActiveSubscriptionAsync()
    {
        try
        {
            if (!IsUserAdmin())
            {
                return BaseResponse<List<CustomerSubscriptionInfo>>.ErrorResult(
                    "Chỉ ADMIN mới có thể xem danh sách khách hàng");
            }

            var customerRole = await _roleRepository.GetQueryable()
                .FirstOrDefaultAsync(r => r.RoleName == "CUSTOMER");

            if (customerRole == null)
            {
                return BaseResponse<List<CustomerSubscriptionInfo>>.ErrorResult("Không tìm thấy vai trò CUSTOMER");
            }

            // Lấy danh sách khách hàng có vai trò CUSTOMER
            var customers = await _userRepository.GetQueryable()
                .Where(u => u.UserRoles.Any(ur => ur.RoleID == customerRole.Id) && !u.IsDeleted)
                .ToListAsync();

            if (!customers.Any())
            {
                return BaseResponse<List<CustomerSubscriptionInfo>>.SuccessResult(
                    new List<CustomerSubscriptionInfo>(),
                    "Không có khách hàng nào có vai trò CUSTOMER");
            }

            var result = new List<CustomerSubscriptionInfo>();

            // Xử lý từng khách hàng
            foreach (var customer in customers)
            {
                // Lấy tất cả organization của khách hàng
                var organizations = await _unitOfWork.GetRepositoryByEntity<Organization>().GetQueryable()
                    .Where(o => o.UserID == customer.Id && !o.IsDeleted)
                    .ToListAsync();

                foreach (var organization in organizations)
                {
                    // Lấy tất cả công ty của organization
                    var companies = await _unitOfWork.GetRepositoryByEntity<Company>().GetQueryable()
                        .Where(c => c.OrganizationID == organization.Id && !c.IsDeleted)
                        .ToListAsync();

                    foreach (var company in companies)
                    {
                        // Lấy đơn đặt hàng hoạt động mới nhất
                        var latestActiveOrder = await _unitOfWork.GetRepositoryByEntity<Order>().GetQueryable()
                            .Where(o => o.CompanyId == company.Id &&
                                        o.OrderStatus == OrderStatus.COMPLETED &&
                                        !o.IsDeleted)
                            .OrderByDescending(o => o.CreatedDate)
                            .FirstOrDefaultAsync();

                        // Bỏ qua nếu không có đơn đặt hàng hoạt động
                        if (latestActiveOrder == null)
                            continue;

                        // Tính toán số thiết bị đã được gán cho khách hàng
                        var assignedDevices = await _unitOfWork.GetRepositoryByEntity<Device>().GetQueryable()
                            .Where(d => d.UserID == customer.Id && d.CompanyID == company.Id && !d.IsDeleted)
                            .SumAsync(d => d.TotalQuantity);

                        // Tạo thông tin subscription
                        result.Add(new CustomerSubscriptionInfo
                        {
                            UserID = customer.Id,
                            PersonName = customer.PersonName,
                            Email = customer.Email,
                            PhoneNumber = customer.PhoneNumber,
                            OrganizationName = organization.OrganizationName,
                            OrganizationID = organization.Id,
                            CompanyName = company.CompanyName,
                            CompanyID = company.Id, // Thêm ID của công ty nếu cần
                            TotalDevicesLimit = latestActiveOrder.TotalDevices,
                            CurrentAssignedDevices = assignedDevices
                        });
                    }
                }
            }

            if (!result.Any())
            {
                return BaseResponse<List<CustomerSubscriptionInfo>>.SuccessResult(
                    new List<CustomerSubscriptionInfo>(),
                    "Không có khách hàng nào có đơn đặt hàng hoạt động");
            }

            return BaseResponse<List<CustomerSubscriptionInfo>>.SuccessResult(
                result,
                $"Danh sách {result.Count} subscription của khách hàng có đơn đặt hàng hoạt động");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi lấy danh sách khách hàng có đơn đặt hàng");
            return BaseResponse<List<CustomerSubscriptionInfo>>.ErrorResult(
                "Lỗi khi lấy danh sách khách hàng có đơn đặt hàng");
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
                    g.RoomGates.FirstOrDefault(ga => !ga.IsDeleted).Room.Location.CompanyID,
                    g.RoomGates.FirstOrDefault(ga => !ga.IsDeleted).Room.Location.Company.CompanyName,
                    g.RoomGates.FirstOrDefault(ga => !ga.IsDeleted).Room.Location.Company.OrganizationID,
                    g.RoomGates.FirstOrDefault(ga => !ga.IsDeleted).Room.Location.Company.Organization
                        .OrganizationName,
                    g.RoomGates
                        .Where(rg => !rg.IsDeleted)
                        .Select(ga => new GateAssignmentResponse(
                            ga.Room.Id,
                            ga.Room.RoomNumber,
                            ga.Room.Floor,
                            ga.Room.Location.Address,
                            ga.Room.Location.Company.CompanyName,
                            ga.Room.Location.Company.Organization.OrganizationName,
                            ga.AssignedQuantity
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
                            gd.AssignedQuantity,
                            gd.StartDate,
                            gd.EndDate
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
                var deviceAssignmentRepo = _unitOfWork.GetRepositoryByEntity<GateDevice>();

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

                var deviceAssignments = await deviceAssignmentRepo.GetQueryable()
                    .Where(da => gateIds.Contains(da.GateID))
                    .ToListAsync();

                foreach (var assignment in deviceAssignments)
                {
                    await deviceAssignmentRepo.DeleteAsync(assignment.Id);
                    _logger.LogInformation("Deleted Device Assignment {DeviceAssignmentId} for Device {DeviceId}",
                        assignment.Id, assignment.DeviceID);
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
                    var query = _repository.GetQueryable().Where(d => !d.IsDeleted);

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

                    // Apply dynamic sorting based on orderBy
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
                        query = query.OrderByDescending(d => d.CreatedDate); // Default sorting
                    }

                    var totalCount = await query.CountAsync(cancellationToken);

                    var devices = await query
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
                            d.UserDevices.Where(ud => !ud.IsDeleted).Sum(ud => ud.AssignedQuantity) +
                            d.GateDevices.Where(gd => !gd.IsDeleted).Sum(gd => gd.AssignedQuantity),
                            d.GateDevices.Select(da => new DeviceAssignmentResponse(
                                da.Gate.Id,
                                da.Gate.GateName,
                                da.Gate.Model,
                                da.Gate.RoomGates.SingleOrDefault(rg => !rg.IsDeleted).Room.RoomNumber,
                                da.Gate.RoomGates.SingleOrDefault(rg => !rg.IsDeleted).Room.Floor,
                                da.Gate.RoomGates.SingleOrDefault(rg => !rg.IsDeleted).Room.Location.CompanyID,
                                da.Gate.RoomGates.SingleOrDefault(rg => !rg.IsDeleted).Room.Location.Company
                                    .CompanyName,
                                da.Gate.RoomGates.SingleOrDefault(rg => !rg.IsDeleted).Room.Location.Company
                                    .OrganizationID,
                                da.Gate.RoomGates.SingleOrDefault(rg => !rg.IsDeleted).Room.Location.Company
                                    .Organization.OrganizationName,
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
                .Include(d => d.UserDevices)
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

            int totalAssignedToGates = device.GateDevices.Sum(da => da.AssignedQuantity);

            int totalAssignedToUsers = device.UserDevices
                .Where(ud => !ud.IsDeleted)
                .Sum(ud => ud.AssignedQuantity);

            int totalAssigned = totalAssignedToGates + totalAssignedToUsers;

            if (request.Quantity < totalAssigned)
            {
                return BaseResponse<DeviceDetailResponse>.ErrorResult(
                    $"Không thể giảm số lượng xuống dưới số lượng đã phân công ({totalAssigned}). " +
                    $"Đã phân công cho cổng: {totalAssignedToGates}, Đã phân công cho khách hàng: {totalAssignedToUsers}");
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

            var companyIds = requests.Select(r => r.CompanyId).Distinct().ToList();
            var companyRepo = _unitOfWork.GetRepositoryByEntity<Company>();
            var companies = await companyRepo.GetQueryable()
                .Include(c => c.Organization)
                .Where(c => companyIds.Contains(c.Id))
                .ToListAsync();

            if (companies.Count != companyIds.Count)
            {
                return BaseResponse<DeviceDetailResponse>.ErrorResult("Một hoặc nhiều công ty không tồn tại");
            }

            // Kiểm tra customerId và đảm bảo tất cả công ty thuộc cùng một customer
            var customerId = companies.First().Organization.UserID;
            if (companies.Any(c => c.Organization.UserID != customerId))
            {
                return BaseResponse<DeviceDetailResponse>.ErrorResult(
                    "Các công ty trong danh sách không thuộc cùng một khách hàng");
            }

            var customerUserRepo = _unitOfWork.GetRepositoryByEntity<ApplicationUser>();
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

            var activeOrders = new Dictionary<Guid, Order>();
            var currentAssignedDevicesByCompany = new Dictionary<Guid, int>();
            foreach (var company in companies)
            {
                var activeOrder = await GetActiveOrderForCompany(company.Id);
                if (!activeOrder.Success)
                {
                    return BaseResponse<DeviceDetailResponse>.ErrorResult(
                        $"Công ty {company.CompanyName}: {activeOrder.Message}");
                }

                activeOrders[company.Id] = activeOrder.Data;

                var currentAssigned = await GetTotalAssignedDevicesForCompany(company.Id);
                currentAssignedDevicesByCompany[company.Id] = currentAssigned;
            }

            var requestedDevicesByCompany = requests
                .GroupBy(r => r.CompanyId)
                .ToDictionary(g => g.Key, g => g.Sum(r => r.Quantity));

            foreach (var companyId in requestedDevicesByCompany.Keys)
            {
                var currentAssigned = currentAssignedDevicesByCompany[companyId];
                var requestedTotal = requestedDevicesByCompany[companyId];
                var totalLimit = activeOrders[companyId].TotalDevices;

                if (currentAssigned + requestedTotal > totalLimit)
                {
                    var companyName = companies.First(c => c.Id == companyId).CompanyName;
                    return BaseResponse<DeviceDetailResponse>.ErrorResult(
                        $"Công ty {companyName}: Vượt quá giới hạn thiết bị của đơn hàng. " +
                        $"Đã sử dụng: {currentAssigned}, Yêu cầu thêm: {requestedTotal}, Giới hạn: {totalLimit}");
                }
            }

            var deviceRepo = _unitOfWork.GetRepositoryByEntity<Device>();
            var userDeviceRepo = _unitOfWork.GetRepositoryByEntity<UserDevice>();
            var now = GetLocalTime();
            var adminRoleName = await GetAdminRoleName();
            var adminUser = await GetAdminUser();

            var assignmentResults = new List<string>();
            List<Device> devicesToAssign = new List<Device>();

            await _unitOfWork.ExecuteInTransactionAsync(async () =>
            {
                foreach (var request in requests)
                {
                    var device = await deviceRepo.GetQueryable()
                        .FirstOrDefaultAsync(d => d.Id == request.DeviceId && d.UserID == adminUser.Id && !d.IsDeleted);

                    if (device == null)
                    {
                        throw new Exception($"Không tìm thấy thiết bị với ID {request.DeviceId}");
                    }

                    var totalAssigned = await userDeviceRepo.GetQueryable()
                        .Where(ud => ud.DeviceID == device.Id && !ud.IsDeleted)
                        .SumAsync(ud => ud.AssignedQuantity);
                    var availableQuantity = device.TotalQuantity - totalAssigned;

                    if (availableQuantity < request.Quantity)
                    {
                        throw new Exception($"Thiết bị {device.DeviceName} không đủ số lượng khả dụng. " +
                                            $"Khả dụng: {availableQuantity}, Yêu cầu: {request.Quantity}");
                    }

                    var customerDevice = await deviceRepo.GetQueryable()
                        .FirstOrDefaultAsync(d => d.SerialNumber == device.SerialNumber &&
                                                  d.UserID == customerUser.Id &&
                                                  d.CompanyID == request.CompanyId &&
                                                  !d.IsDeleted);

                    if (customerDevice == null)
                    {
                        customerDevice = new Device
                        {
                            UserID = customerUser.Id,
                            CompanyID = request.CompanyId,
                            DeviceName = device.DeviceName,
                            SerialNumber = device.SerialNumber,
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
                        await deviceRepo.AddAsync(customerDevice);
                    }
                    else
                    {
                        customerDevice.TotalQuantity += request.Quantity;
                        customerDevice.LastUpdatedDate = now;
                        customerDevice.LastUpdatedBy = adminRoleName;
                        await deviceRepo.UpdateAsync(customerDevice);
                    }

                    device.LastUpdatedDate = now;
                    device.LastUpdatedBy = adminRoleName;
                    await deviceRepo.UpdateAsync(device);

                    var userDevice = await userDeviceRepo.GetQueryable()
                        .FirstOrDefaultAsync(ud =>
                            ud.DeviceID == device.Id && ud.UserID == customerUser.Id && !ud.IsDeleted);

                    if (userDevice == null)
                    {
                        userDevice = new UserDevice
                        {
                            UserID = customerUser.Id,
                            DeviceID = device.Id,
                            AssignedQuantity = request.Quantity,
                            AssignmentDate = now,
                            CreatedBy = adminRoleName,
                            CreatedDate = now
                        };
                        await userDeviceRepo.AddAsync(userDevice);
                    }
                    else
                    {
                        userDevice.AssignedQuantity += request.Quantity;
                        userDevice.LastUpdatedDate = now;
                        userDevice.LastUpdatedBy = adminRoleName;
                        await userDeviceRepo.UpdateAsync(userDevice);
                    }

                    devicesToAssign.Add(customerDevice);
                    var companyName = companies.First(c => c.Id == request.CompanyId).CompanyName;
                    assignmentResults.Add(
                        $"Đã gán {request.Quantity} thiết bị {device.DeviceName} cho công ty {companyName}");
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
        Guid gateId,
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

            // Validate từng yêu cầu trong batchRequest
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

            // Lấy thông tin cổng (gate)
            var gate = await _gateRepository.GetQueryable()
                .AsSplitQuery()
                .Include(g => g.GateDevices)
                .Include(g => g.RoomGates)
                .ThenInclude(rg => rg.Room)
                .ThenInclude(r => r.Location)
                .ThenInclude(l => l.Company)
                .ThenInclude(c => c.Organization)
                .Include(g => g.RoomGates)
                .ThenInclude(rg => rg.Room)
                .ThenInclude(r => r.Location)
                .ThenInclude(l => l.Company)
                .ThenInclude(c => c.Orders)
                .FirstOrDefaultAsync(g => g.Id == gateId && !g.IsDeleted);

            if (gate == null)
                return BaseResponse<DeviceDetailResponse>.ErrorResult("Không tìm thấy cổng");

            // Kiểm tra quyền sở hữu cổng
            var company = gate.RoomGates
                .Where(rg => !rg.IsDeleted)
                .Select(rg => rg.Room.Location.Company)
                .FirstOrDefault();

            if (company == null)
                return BaseResponse<DeviceDetailResponse>.ErrorResult("Cổng chưa được gán cho phòng hoặc công ty");

            if (company.Organization.UserID != currentUserId)
                return BaseResponse<DeviceDetailResponse>.ErrorResult("Cổng không thuộc về tổ chức của bạn");

            // Kiểm tra trạng thái cổng
            if (gate.Status != GateStatus.ACTIVE)
                return BaseResponse<DeviceDetailResponse>.ErrorResult($"Cổng {gate.GateName} không hoạt động");

            // Lấy order hiện tại để xem thông tin ngày hết hạn
            var activeOrder = company.Orders?
                .Where(o => o.OrderStatus == OrderStatus.COMPLETED && o.IsDeleted == false)
                .OrderByDescending(o => o.CreatedDate)
                .FirstOrDefault();

            if (activeOrder == null)
                return BaseResponse<DeviceDetailResponse>.ErrorResult(
                    "Không tìm thấy gói dịch vụ hoạt động cho công ty này");

            DateTime? orderEndDate = activeOrder.EndDate;
            if (!orderEndDate.HasValue)
                return BaseResponse<DeviceDetailResponse>.ErrorResult("Không xác định được thời hạn của đơn hàng");

            // Kiểm tra giới hạn thiết bị của subscription
            var totalRequestedDevices = batchRequest.Sum(r => r.Quantity);
            var subscriptionLimits = await CheckSubscriptionDeviceLimit(company.Id, totalRequestedDevices);
            if (!subscriptionLimits.Success)
                return BaseResponse<DeviceDetailResponse>.ErrorResult(subscriptionLimits.Message);

            // Kiểm tra dung lượng cổng
            var currentGateAssignments = gate.GateDevices
                .Where(gd => !gd.IsDeleted)
                .Sum(gd => gd.AssignedQuantity);

            if (currentGateAssignments + totalRequestedDevices > gate.TotalQuantity)
                return BaseResponse<DeviceDetailResponse>.ErrorResult(
                    $"Cổng {gate.GateName} không đủ dung lượng. Có sẵn: {gate.TotalQuantity - currentGateAssignments}, Yêu cầu: {totalRequestedDevices}");

            // Lấy danh sách thiết bị (devices) từ batchRequest
            var deviceIds = batchRequest.Select(r => r.DeviceID).Distinct().ToList();
            var devices = await _repository.GetQueryable()
                .Include(d => d.GateDevices)
                .Where(d => deviceIds.Contains(d.Id) && !d.IsDeleted && d.UserID == currentUserId)
                .ToListAsync();

            if (devices.Count != deviceIds.Count)
                return BaseResponse<DeviceDetailResponse>.ErrorResult("Không tìm thấy một hoặc nhiều thiết bị");

            // Kiểm tra thiết bị
            foreach (var device in devices)
            {
                // Kiểm tra quyền sở hữu và công ty
                if (device.CompanyID != company.Id)
                    return BaseResponse<DeviceDetailResponse>.ErrorResult(
                        $"Thiết bị {device.DeviceName} thuộc về công ty khác. Không thể phân công thiết bị giữa các công ty khác nhau.");

                // Kiểm tra trạng thái thiết bị
                if (device.Status == DeviceStatus.MAINTENANCE || device.Status == DeviceStatus.INACTIVE)
                    return BaseResponse<DeviceDetailResponse>.ErrorResult(
                        $"Thiết bị {device.DeviceName} đang ở trạng thái {device.Status} và không thể được lắp đặt");

                // Kiểm tra số lượng khả dụng
                var requestForDevice = batchRequest.First(r => r.DeviceID == device.Id);
                var totalCurrentlyAssigned = device.GateDevices
                    .Where(da => !da.IsDeleted)
                    .Sum(da => da.AssignedQuantity);
                var availableQuantity = device.TotalQuantity - totalCurrentlyAssigned;

                if (availableQuantity < requestForDevice.Quantity)
                    return BaseResponse<DeviceDetailResponse>.ErrorResult(
                        $"Thiết bị {device.DeviceName} không đủ số lượng khả dụng. Yêu cầu: {requestForDevice.Quantity}, Có sẵn: {availableQuantity}");
            }

            var deviceAssignmentRepo = _unitOfWork.GetRepositoryByEntity<GateDevice>();
            var now = GetLocalTime();

            // Thực hiện phân công trong một transaction
            await _unitOfWork.ExecuteInTransactionAsync(async () =>
            {
                foreach (var device in devices)
                {
                    var request = batchRequest.First(r => r.DeviceID == device.Id);

                    // Tìm kiếm phân công hiện tại (nếu có)
                    var existingAssignment = device.GateDevices
                        .FirstOrDefault(da => da.GateID == gate.Id && !da.IsDeleted);

                    if (existingAssignment != null)
                    {
                        // Cập nhật phân công hiện tại
                        existingAssignment.AssignedQuantity += request.Quantity;
                        existingAssignment.LastUpdatedDate = now;
                        existingAssignment.LastUpdatedBy = userPersonName;
                        existingAssignment.StartDate = request.StartDate;
                        existingAssignment.EndDate = orderEndDate;
                        await deviceAssignmentRepo.UpdateAsync(existingAssignment);
                    }
                    else
                    {
                        // Tạo phân công mới
                        var newAssignment = new GateDevice
                        {
                            DeviceID = device.Id,
                            GateID = gate.Id,
                            AssignedQuantity = request.Quantity,
                            StartDate = request.StartDate,
                            EndDate = orderEndDate,
                            InstalledBy = userPersonName,
                            CreatedBy = userPersonName,
                            CreatedDate = now
                        };
                        await deviceAssignmentRepo.AddAsync(newAssignment);
                    }

                    var totalAssigned = device.GateDevices
                        .Where(da => !da.IsDeleted)
                        .Sum(da => da.AssignedQuantity) + request.Quantity;

                    device.Status = totalAssigned >= device.TotalQuantity
                        ? DeviceStatus.INSTALLED
                        : DeviceStatus.AVAILABLE;

                    device.LastUpdatedDate = now;
                    device.LastUpdatedBy = userPersonName;
                    await _repository.UpdateAsync(device);
                }

                await _unitOfWork.SaveChangesAsync();
            });

            await InvalidateCache(GetAllItemsCacheKey());
            foreach (var deviceId in deviceIds)
            {
                await InvalidateCache(GetItemCacheKey(deviceId));
            }

            var adminUser = await GetAdminUser();
            if (adminUser != null)
            {
                var startDate = batchRequest.First().StartDate;
                var notificationRepo = _unitOfWork.GetRepositoryByEntity<Notification>();
                var notification = new Notification
                {
                    UserId = adminUser.Id,
                    Title = "Phân công thiết bị theo lô hoàn tất",
                    Message =
                        $"Đã phân công {deviceIds.Count} thiết bị cho cổng {gate.GateName}, bắt đầu từ ngày {startDate:dd/MM/yyyy}.",
                    CreatedDate = DateTime.UtcNow,
                    IsRead = false,
                    EndDate = DateTime.UtcNow.AddDays(7)
                };
                await notificationRepo.AddAsync(notification);
                await _unitOfWork.SaveChangesAsync();
            }

            return BaseResponse<DeviceDetailResponse>.SuccessResult(
                null,
                $"Phân công {deviceIds.Count} thiết bị cho cổng {gate.GateName} thành công. Tổng số thiết bị đã phân công cho cổng: {currentGateAssignments + totalRequestedDevices}."
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi phân công thiết bị cho cổng với ID {GateId}", gateId);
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
                                          (g.GateDevices.Any(gd => !gd.IsDeleted &&
                                                                   gd.Device.UserID == currentUserId) ||
                                           g.RoomGates.Any(rg => !rg.IsDeleted &&
                                                                 rg.Room.Location.Company.Organization.UserID ==
                                                                 currentUserId)));

            if (gate == null)
            {
                return BaseResponse<UnassignDeviceFromGateResponse>.ErrorResult(
                    "Không tìm thấy cổng hoặc cổng không thuộc về tổ chức của bạn");
            }

            var deviceAssignmentRepo = _unitOfWork.GetRepositoryByEntity<GateDevice>();
            var now = GetLocalTime();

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

            // Tìm thiết bị của khách hàng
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

            // Tìm thiết bị gốc của admin dựa trên serial number
            var originalSerialNumber = device.SerialNumber;
            var adminUser = await GetAdminUser();
            if (adminUser == null)
            {
                return BaseResponse<UnassignDeviceFromCustomerResponse>.ErrorResult("Không tìm thấy người dùng ADMIN");
            }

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
                await _unitOfWork.SaveChangesAsync();
            }

            var userDeviceRepo = _unitOfWork.GetRepositoryByEntity<UserDevice>();
            var userDevice = await userDeviceRepo.GetQueryable()
                .FirstOrDefaultAsync(ud =>
                    ud.DeviceID == originalDevice.Id &&
                    ud.UserID == request.UserID &&
                    !ud.IsDeleted);

            if (userDevice == null || userDevice.AssignedQuantity < request.Quantity)
            {
                return BaseResponse<UnassignDeviceFromCustomerResponse>.ErrorResult(
                    $"Số lượng cần gỡ bỏ ({request.Quantity}) vượt quá số lượng đã phân công ({userDevice?.AssignedQuantity ?? 0})");
            }

            var now = GetLocalTime();
            var adminRoleName = await GetAdminRoleName();

            await _unitOfWork.ExecuteInTransactionAsync(async () =>
            {
                if (userDevice.AssignedQuantity == request.Quantity)
                {
                    device.IsDeleted = true;
                    device.LastUpdatedDate = now;
                    device.LastUpdatedBy = adminRoleName;
                    await _repository.UpdateAsync(device);

                    userDevice.IsDeleted = true;
                    userDevice.LastUpdatedDate = now;
                    userDevice.LastUpdatedBy = adminRoleName;
                    await userDeviceRepo.UpdateAsync(userDevice);
                }
                else
                {
                    userDevice.AssignedQuantity -= request.Quantity;
                    device.TotalQuantity -= request.Quantity;

                    if (device.TotalQuantity == 0)
                    {
                        device.IsDeleted = true;
                    }

                    device.Status = DeviceStatus.AVAILABLE;
                    device.LastUpdatedDate = now;
                    device.LastUpdatedBy = adminRoleName;
                    await _repository.UpdateAsync(device);

                    userDevice.LastUpdatedDate = now;
                    userDevice.LastUpdatedBy = adminRoleName;
                    await userDeviceRepo.UpdateAsync(userDevice);
                }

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
                .Include(d => d.UserDevices)
                .FirstOrDefaultAsync(d => d.Id == id);

            if (device == null)
                return BaseResponse<bool>.ErrorResult("Thiết bị không tìm thấy");

            if (device.GateDevices.Any())
                return BaseResponse<bool>.ErrorResult("Không thể xóa thiết bị đã có các đơn vị được phân công");

            if (device.Status == DeviceStatus.INSTALLED)
                return BaseResponse<bool>.ErrorResult("Không thể xóa thiết bị đã được lắp đặt");

            if (device.UserDevices.Any(ud => !ud.IsDeleted))
                return BaseResponse<bool>.ErrorResult("Không thể xóa thiết bị đã được phân công cho khách hàng");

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
    private async Task<(bool Success, string Message)> CheckSubscriptionDeviceLimit(Guid companyId,
        int requestedDevices)
    {
        try
        {
            var companyRepository = _unitOfWork.GetRepositoryByEntity<Company>();
            var company = await companyRepository.GetQueryable()
                .Include(c => c.Orders)
                .FirstOrDefaultAsync(c => c.Id == companyId);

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

            // Sử dụng phương thức tính đúng số lượng thiết bị đã được gán
            var totalAssignedDevices = await GetTotalAssignedDevicesByCompanyForUser(companyId, GetCurrentUserId());

            _logger.LogInformation(
                "CheckSubscriptionDeviceLimit: CompanyId={CompanyId}, TotalAssignedDevices={TotalAssignedDevices}, RequestedDevices={RequestedDevices}, Limit={Limit}",
                companyId, totalAssignedDevices, requestedDevices, activeOrder.TotalDevices);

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
            .AsNoTracking()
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

    private async Task<int> GetTotalAssignedDevicesForCompany(Guid companyId)
    {
        var deviceRepo = _unitOfWork.GetRepositoryByEntity<Device>();

        var totalQuantity = await deviceRepo.GetQueryable()
            .AsNoTracking()
            .Where(d => d.CompanyID == companyId && !d.IsDeleted)
            .SumAsync(d => d.TotalQuantity);

        return totalQuantity;
    }

    private async Task<BaseResponse<Order>> GetActiveOrderForCompany(Guid companyId)
    {
        var companyRepo = _unitOfWork.GetRepositoryByEntity<Company>();
        var company = await companyRepo.GetQueryable()
            .Where(c => c.Id == companyId)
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
            return BaseResponse<Order>.ErrorResult("Không có đơn hàng hoạt động cho công ty này");
        }

        return BaseResponse<Order>.SuccessResult(activeOrder);
    }

    private IQueryable<Device> ApplyOrdering(IQueryable<Device> query, string propertyName, bool isDescending)
    {
        return propertyName.ToLower() switch
        {
            "devicename" => isDescending
                ? query.OrderByDescending(d => d.DeviceName)
                : query.OrderBy(d => d.DeviceName),
            "serialnumber" => isDescending
                ? query.OrderByDescending(d => d.SerialNumber)
                : query.OrderBy(d => d.SerialNumber),
            "model" => isDescending
                ? query.OrderByDescending(d => d.Model)
                : query.OrderBy(d => d.Model),
            "status" => isDescending
                ? query.OrderByDescending(d => d.Status)
                : query.OrderBy(d => d.Status),
            "totalquantity" => isDescending
                ? query.OrderByDescending(d => d.TotalQuantity)
                : query.OrderBy(d => d.TotalQuantity),
            "manufacturedate" => isDescending
                ? query.OrderByDescending(d => d.ManufactureDate)
                : query.OrderBy(d => d.ManufactureDate),
            "createddate" => isDescending
                ? query.OrderByDescending(d => d.CreatedDate)
                : query.OrderBy(d => d.CreatedDate),
            _ => query.OrderByDescending(d => d.CreatedDate) // Default sort
        };
    }

    #endregion
}