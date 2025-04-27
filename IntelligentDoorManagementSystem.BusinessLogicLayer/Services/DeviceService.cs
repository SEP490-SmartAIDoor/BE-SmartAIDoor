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
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;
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
    private readonly IEmailService _emailService;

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
        IEmailService emailService,
        IDistributedCache cache)
        : base(unitOfWork, mapper, logger, cache)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
        _httpContextAccessor = httpContextAccessor;
        _createOrUpdateDeviceValidator = createOrUpdateDeviceValidator;
        _assignDeviceValidator = assignDeviceValidator;
        _emailService = emailService;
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
                            d.UserID != adminUser.Id &&
                            d.User.UserRoles.Any(ur => ur.Role.RoleName == "CUSTOMER"))
                .OrderByDescending(d => d.CreatedDate)
                .Select(d => new DeviceAssignedByAdminResponse
                {
                    DeviceId = d.Id,
                    DeviceName = d.DeviceName,
                    Code = d.Code,
                    SerialNumber = d.SerialNumber,
                    Model = d.Model,
                    CompanyId = d.CompanyID,
                    CustomerInfo = new CustomerInfoResponse
                    {
                        UserId = d.User.Id,
                        PersonName = d.User.PersonName,
                        Email = d.User.Email,
                        OrganizationId = d.User.Organizations.FirstOrDefault().Id,
                        OrganizationName = d.User.Organizations.FirstOrDefault().OrganizationName,
                        CompanyId = d.Id,
                        CompanyName = d.Company.CompanyName
                    },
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
                            StartDate = da.StartDate,
                            EndDate = da.EndDate
                        }).ToList()
                })
                .ToListAsync();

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
                    var baseDevices = await _repository.GetQueryable()
                        .Where(d => !d.IsDeleted)
                        .OrderByDescending(d => d.CreatedDate)
                        .Select(d => new
                        {
                            d.Id,
                            d.DeviceName,
                            d.SerialNumber,
                            d.Code,
                            d.Manufacturer,
                            d.Model,
                            d.CreatedDate,
                            d.Status,
                            d.ManufactureDate,
                            DeviceAssignments = d.GateDevices.Select(da => new DeviceAssignmentResponse(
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
                                da.StartDate,
                                da.EndDate,
                                da.Gate.RoomGates.Where(rg => !rg.IsDeleted).Select(rg => rg.RoomID).FirstOrDefault()
                            )).ToList()
                        })
                        .ToListAsync(cancellationToken);

                    return baseDevices.Select(d => new DeviceDetailResponse(
                        d.Id,
                        d.DeviceName,
                        d.SerialNumber,
                        d.Code,
                        d.Manufacturer,
                        d.Model,
                        d.CreatedDate,
                        d.Status,
                        d.ManufactureDate,
                        d.DeviceAssignments,
                        null,
                        new List<InstallationInfo>()
                    )).ToList();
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
            await InvalidateCache(GetAllItemsCacheKey());
            var cacheKey = GetItemCacheKey(id);
            if (!IsUserAdmin() && !IsUserCustomer())
            {
                return BaseResponse<DeviceDetailResponse>.ErrorResult("Không có quyền truy cập thiết bị");
            }

            var device = await GetFromCacheOrDatabase<DeviceDetailResponse>(
                cacheKey,
                async () =>
                {
                    var baseDevice = await _repository.GetQueryable()
                        .Where(d => d.Id == id && !d.IsDeleted)
                        .Select(d => new
                        {
                            d.Id,
                            d.DeviceName,
                            d.SerialNumber,
                            d.Code,
                            d.Manufacturer,
                            d.Model,
                            d.CreatedDate,
                            d.Status,
                            d.ManufactureDate,
                            d.UserID,
                        })
                        .SingleOrDefaultAsync();

                    if (baseDevice == null)
                        return null;

                    var deviceAssignments = await _unitOfWork.GetRepositoryByEntity<GateDevice>().GetQueryable()
                        .Where(gd => gd.DeviceID == id && !gd.IsDeleted)
                        .Select(da => new
                        {
                            GateId = da.Gate.Id,
                            GateName = da.Gate.GateName,
                            GateModel = da.Gate.Model,
                            RoomNumber = da.Gate.RoomGates
                                .Where(rg => !rg.IsDeleted)
                                .Select(rg => rg.Room.RoomNumber)
                                .FirstOrDefault(),
                            Floor = da.Gate.RoomGates
                                .Where(rg => !rg.IsDeleted)
                                .Select(rg => rg.Room.Floor)
                                .FirstOrDefault(),
                            CompanyID = da.Gate.RoomGates
                                .Where(rg => !rg.IsDeleted)
                                .Select(rg => rg.Room.Location.CompanyID)
                                .FirstOrDefault(),
                            CompanyName = da.Gate.RoomGates
                                .Where(rg => !rg.IsDeleted)
                                .Select(rg => rg.Room.Location.Company.CompanyName)
                                .FirstOrDefault(),
                            OrganizationID = da.Gate.RoomGates
                                .Where(rg => !rg.IsDeleted)
                                .Select(rg => rg.Room.Location.Company.OrganizationID)
                                .FirstOrDefault(),
                            OrganizationName = da.Gate.RoomGates
                                .Where(rg => !rg.IsDeleted)
                                .Select(rg => rg.Room.Location.Company.Organization.OrganizationName)
                                .FirstOrDefault(),
                            da.StartDate,
                            da.EndDate,
                            RoomId = da.Gate.RoomGates
                                .Where(rg => !rg.IsDeleted)
                                .Select(rg => rg.RoomID)
                                .FirstOrDefault()
                        })
                        .ToListAsync();

                    var mappedAssignments = deviceAssignments.Select(da => new DeviceAssignmentResponse(
                        da.GateId,
                        da.GateName,
                        da.GateModel,
                        da.RoomNumber,
                        da.Floor,
                        da.CompanyID,
                        da.CompanyName ?? string.Empty,
                        da.OrganizationID,
                        da.OrganizationName ?? string.Empty,
                        da.StartDate,
                        da.EndDate,
                        da.RoomId
                    )).ToList();

                    CustomerInfoResponse customerInfo = null;
                    List<InstallationInfo> installationDates = new List<InstallationInfo>();

                    var currentUserId = GetCurrentUserId();

                    if (IsUserAdmin())
                    {
                        var adminUser = await GetAdminUser();

                        if (baseDevice.UserID == adminUser?.Id)
                        {
                            var customerDevice = await _repository.GetQueryable()
                                .Where(d => d.SerialNumber == baseDevice.SerialNumber &&
                                            d.UserID != adminUser.Id &&
                                            d.User.UserRoles.Any(ur => ur.Role.RoleName == "CUSTOMER") &&
                                            !d.IsDeleted)
                                .Select(d => new
                                {
                                    DeviceId = d.Id,
                                    UserId = d.User.Id,
                                    PersonName = d.User.PersonName,
                                    Email = d.User.Email,
                                    OrganizationId = d.Company.OrganizationID,
                                    OrganizationName = d.Company.Organization.OrganizationName,
                                    CompanyId = d.CompanyID,
                                    CompanyName = d.Company.CompanyName
                                })
                                .FirstOrDefaultAsync();

                            if (customerDevice != null)
                            {
                                var customerInstallations = await _unitOfWork.GetRepositoryByEntity<GateDevice>()
                                    .GetQueryable()
                                    .Where(gd => gd.Device.SerialNumber == baseDevice.SerialNumber &&
                                                 gd.Device.UserID == customerDevice.UserId &&
                                                 !gd.IsDeleted)
                                    .Select(gd => new
                                    {
                                        StartDate = gd.StartDate,
                                        GateId = gd.Gate.Id,
                                        GateName = gd.Gate.GateName,
                                        RoomId = gd.Gate.RoomGates
                                            .Where(rg => !rg.IsDeleted)
                                            .Select(rg => rg.RoomID)
                                            .FirstOrDefault(),
                                        RoomName = gd.Gate.RoomGates
                                            .Where(rg => !rg.IsDeleted)
                                            .Select(rg => rg.Room.Description)
                                            .FirstOrDefault() ?? string.Empty,
                                        Floor = gd.Gate.RoomGates
                                            .Where(rg => !rg.IsDeleted)
                                            .Select(rg => rg.Room.Floor)
                                            .FirstOrDefault() ?? string.Empty,
                                        RoomNumber = gd.Gate.RoomGates
                                            .Where(rg => !rg.IsDeleted)
                                            .Select(rg => rg.Room.RoomNumber)
                                            .FirstOrDefault() ?? string.Empty,
                                        LocationId = gd.Gate.RoomGates
                                            .Where(rg => !rg.IsDeleted)
                                            .Select(rg => rg.Room.LocationID)
                                            .FirstOrDefault(),
                                        Address = gd.Gate.RoomGates
                                            .Where(rg => !rg.IsDeleted)
                                            .Select(rg => rg.Room.Location.Address)
                                            .FirstOrDefault() ?? string.Empty,
                                        City = gd.Gate.RoomGates
                                            .Where(rg => !rg.IsDeleted)
                                            .Select(rg => rg.Room.Location.City)
                                            .FirstOrDefault() ?? string.Empty,
                                        District = gd.Gate.RoomGates
                                            .Where(rg => !rg.IsDeleted)
                                            .Select(rg => rg.Room.Location.District)
                                            .FirstOrDefault() ?? string.Empty
                                    })
                                    .ToListAsync();

                                installationDates = customerInstallations
                                    .Select(ci => new InstallationInfo
                                    {
                                        StartDate = ci.StartDate,
                                        GateId = ci.GateId,
                                        GateName = ci.GateName,
                                        RoomId = ci.RoomId,
                                        RoomName = ci.RoomName,
                                        Floor = ci.Floor,
                                        RoomNumber = ci.RoomNumber,
                                        LocationId = ci.LocationId,
                                        Address = ci.Address,
                                        City = ci.City,
                                        District = ci.District
                                    })
                                    .ToList();

                                customerInfo = new CustomerInfoResponse
                                {
                                    UserId = customerDevice.UserId,
                                    PersonName = customerDevice.PersonName,
                                    Email = customerDevice.Email,
                                    OrganizationId = customerDevice.OrganizationId,
                                    OrganizationName = customerDevice.OrganizationName,
                                    CompanyId = customerDevice.CompanyId,
                                    CompanyName = customerDevice.CompanyName
                                };
                            }
                        }
                        else
                        {
                            try
                            {
                                var detailedInstallationInfo = await GetDetailedInstallationInfoAsync(id);
                                if (detailedInstallationInfo != null)
                                {
                                    customerInfo = detailedInstallationInfo.CustomerInfo;
                                    installationDates = detailedInstallationInfo.InstallationDates;
                                }
                            }
                            catch (Exception ex)
                            {
                                _logger.LogError(ex, "Lỗi khi lấy thông tin lắp đặt chi tiết cho thiết bị {Id}", id);
                            }
                        }
                    }
                    else if (IsUserCustomer())
                    {
                        if (baseDevice.UserID != currentUserId)
                        {
                            var customerDevice = await _repository.GetQueryable()
                                .Where(d => d.SerialNumber == baseDevice.SerialNumber &&
                                            d.UserID == currentUserId &&
                                            !d.IsDeleted)
                                .Select(d => d.Id)
                                .FirstOrDefaultAsync();

                            if (customerDevice == Guid.Empty)
                            {
                                return null;
                            }

                            var customerDeviceResponse = await GetByIdAsync(customerDevice);
                            return customerDeviceResponse.Data;
                        }

                        var gateDevices = await _unitOfWork.GetRepositoryByEntity<GateDevice>().GetQueryable()
                            .Where(gd => gd.DeviceID == id && !gd.IsDeleted)
                            .Select(gd => new
                            {
                                StartDate = gd.StartDate,
                                GateId = gd.GateID,
                                GateName = gd.Gate.GateName,
                                RoomId = gd.Gate.RoomGates
                                    .Where(rg => !rg.IsDeleted)
                                    .Select(rg => rg.RoomID)
                                    .FirstOrDefault(),
                                RoomName = gd.Gate.RoomGates
                                    .Where(rg => !rg.IsDeleted)
                                    .Select(rg => rg.Room.Description)
                                    .FirstOrDefault() ?? string.Empty,
                                Floor = gd.Gate.RoomGates
                                    .Where(rg => !rg.IsDeleted)
                                    .Select(rg => rg.Room.Floor)
                                    .FirstOrDefault() ?? string.Empty,
                                RoomNumber = gd.Gate.RoomGates
                                    .Where(rg => !rg.IsDeleted)
                                    .Select(rg => rg.Room.RoomNumber)
                                    .FirstOrDefault() ?? string.Empty
                            })
                            .ToListAsync();

                        installationDates = gateDevices
                            .Select(gd => new InstallationInfo
                            {
                                StartDate = gd.StartDate,
                                GateId = gd.GateId,
                                GateName = gd.GateName,
                                RoomId = gd.RoomId,
                                RoomName = gd.RoomName,
                                Floor = gd.Floor,
                                RoomNumber = gd.RoomNumber
                            })
                            .ToList();
                    }

                    return new DeviceDetailResponse(
                        baseDevice.Id,
                        baseDevice.DeviceName,
                        baseDevice.SerialNumber,
                        baseDevice.Code,
                        baseDevice.Manufacturer,
                        baseDevice.Model,
                        baseDevice.CreatedDate,
                        baseDevice.Status,
                        baseDevice.ManufactureDate,
                        mappedAssignments,
                        customerInfo,
                        installationDates
                    );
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

            foreach (var customer in customers)
            {
                var organizations = await _unitOfWork.GetRepositoryByEntity<Organization>().GetQueryable()
                    .Where(o => o.UserID == customer.Id && !o.IsDeleted)
                    .ToListAsync();

                foreach (var organization in organizations)
                {
                    var companies = await _unitOfWork.GetRepositoryByEntity<Company>().GetQueryable()
                        .Where(c => c.OrganizationID == organization.Id && !c.IsDeleted)
                        .ToListAsync();

                    foreach (var company in companies)
                    {
                        var latestActiveOrder = await _unitOfWork.GetRepositoryByEntity<Order>().GetQueryable()
                            .Where(o => o.CompanyId == company.Id &&
                                        o.OrderStatus == OrderStatus.COMPLETED &&
                                        !o.IsDeleted)
                            .OrderByDescending(o => o.CreatedDate)
                            .FirstOrDefaultAsync();

                        if (latestActiveOrder == null)
                            continue;

                        var currentAssignedDevices = await GetTotalAssignedDevicesForCompany(company.Id);

                        result.Add(new CustomerSubscriptionInfo
                        {
                            UserID = customer.Id,
                            PersonName = customer.PersonName,
                            Email = customer.Email,
                            PhoneNumber = customer.PhoneNumber,
                            OrganizationName = organization.OrganizationName,
                            OrganizationID = organization.Id,
                            CompanyName = company.CompanyName,
                            CompanyID = company.Id,
                            TotalDevicesLimit = latestActiveOrder.TotalDevices,
                            CurrentAssignedDevices = currentAssignedDevices,
                            OrderId = latestActiveOrder.Id,
                            StartDate = latestActiveOrder.StartDate,
                            EndDate = latestActiveOrder.EndDate,
                            OrderStatus = latestActiveOrder.OrderStatus,
                            OrderCode = latestActiveOrder.Code,
                            TotalPrice = latestActiveOrder.TotalPrice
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
                    g.Description,
                    g.Code,
                    g.CreatedDate,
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
                            gd.Gate.RoomGates.Where(rg => !rg.IsDeleted).Select(rg => rg.RoomID).FirstOrDefault()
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
            await InvalidatePagedCache();
            var cacheKey = GetPagedCacheKey(pageIndex, pageSize, filter?.ToString(), orderBy, searchTerm);
            if (!IsUserAdmin())
            {
                return BaseListResponse<DeviceDetailResponse>.ErrorResult(
                    "Chỉ ADMIN mới có thể xem danh sách thiết bị");
            }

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
                        query = query.OrderByDescending(d => d.CreatedDate);
                    }

                    var totalCount = await query.CountAsync(cancellationToken);

                    var baseDevices = await query
                        .Skip((pageIndex - 1) * pageSize)
                        .Take(pageSize)
                        .Select(d => new
                        {
                            d.Id,
                            d.DeviceName,
                            d.SerialNumber,
                            d.Code,
                            d.Manufacturer,
                            d.Model,
                            d.CreatedDate,
                            d.Status,
                            d.ManufactureDate,
                            DeviceAssignments = d.GateDevices.Select(da => new DeviceAssignmentResponse(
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
                                da.StartDate,
                                da.EndDate,
                                da.Gate.RoomGates.Where(rg => !rg.IsDeleted).Select(rg => rg.RoomID).FirstOrDefault()
                            )).ToList()
                        })
                        .ToListAsync(cancellationToken);

                    var devices = baseDevices.Select(d => new DeviceDetailResponse(
                        d.Id,
                        d.DeviceName,
                        d.SerialNumber,
                        d.Code,
                        d.Manufacturer,
                        d.Model,
                        d.CreatedDate,
                        d.Status,
                        d.ManufactureDate,
                        d.DeviceAssignments,
                        null,
                        new List<InstallationInfo>()
                    )).ToList();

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

    public async Task<BaseResponse<List<DeviceDetailResponse>>> CreateBatchAsync(
        List<CreateOrUpdateDeviceRequest> requests)
    {
        try
        {
            if (!IsUserAdmin())
            {
                return BaseResponse<List<DeviceDetailResponse>>.ErrorResult("Chỉ ADMIN mới có thể tạo thiết bị");
            }

            if (requests == null || !requests.Any())
                throw new ArgumentNullException(nameof(requests), "Danh sách thiết bị không được để trống");

            var invalidStatusRequests = requests
                .Select((req, index) => new { req, index })
                .Where(x => x.req.Status.HasValue && x.req.Status != DeviceStatus.AVAILABLE)
                .Select(x => x.index + 1)
                .ToList();

            if (invalidStatusRequests.Any())
            {
                return BaseResponse<List<DeviceDetailResponse>>.ErrorResult(
                    $"Thiết bị mới phải ở trạng thái có sẵn");
            }

            var allErrors = new Dictionary<int, List<string>>();
            for (int i = 0; i < requests.Count; i++)
            {
                var request = requests[i];
                ValidationResult validationResult = await _createOrUpdateDeviceValidator.ValidateAsync(request);
                if (!validationResult.IsValid)
                {
                    allErrors[i] = validationResult.Errors.Select(e => e.ErrorMessage).ToList();
                }
            }

            if (allErrors.Any())
            {
                var errorMessages = allErrors
                    .Select(e => $"Thiết bị #{e.Key + 1}: {string.Join(", ", e.Value)}")
                    .ToList();
                return BaseResponse<List<DeviceDetailResponse>>.ErrorResult(
                    $"Lỗi validation: {string.Join("; ", errorMessages)}");
            }

            var duplicateSerials = requests
                .GroupBy(r => r.SerialNumber)
                .Where(g => g.Count() > 1)
                .Select(g => g.Key)
                .ToList();

            if (duplicateSerials.Any())
            {
                return BaseResponse<List<DeviceDetailResponse>>.ErrorResult(
                    $"Có số sê-ri trùng lặp trong danh sách");
            }

            var serialNumbers = requests.Select(r => r.SerialNumber).ToList();
            var existingSerials = await _repository.GetQueryable()
                .Where(d => serialNumbers.Contains(d.SerialNumber) && !d.IsDeleted)
                .Select(d => d.SerialNumber)
                .ToListAsync();

            if (existingSerials.Any())
            {
                return BaseResponse<List<DeviceDetailResponse>>.ErrorResult(
                    $"Thiết bị với số sê-ri đã tồn tại, vui lòng nhập số sê-ri khác");
            }

            var adminUser = await GetAdminUser();
            if (adminUser == null)
            {
                return BaseResponse<List<DeviceDetailResponse>>.ErrorResult("Không tìm thấy người dùng ADMIN");
            }

            var adminRoleName = await GetAdminRoleName();
            var now = GetLocalTime();
            var devices = new List<Device>();

            var today = now.Date;
            var tomorrow = today.AddDays(1);
            var currentCount = await _repository.GetQueryable()
                .CountAsync(d => d.CreatedDate >= today && d.CreatedDate < tomorrow && !d.IsDeleted);

            for (int i = 0; i < requests.Count; i++)
            {
                var request = requests[i];
                var device = _mapper.Map<Device>(request);
                device.Code = GenerateDeviceCode(typeof(Device).Name.ToUpper(), currentCount + i + 1);
                device.CreatedDate = now;
                device.CreatedBy = adminRoleName;
                device.UserID = adminUser.Id;
                device.Status = DeviceStatus.AVAILABLE;
                devices.Add(device);
            }

            await _unitOfWork.ExecuteInTransactionAsync(async () =>
            {
                foreach (var device in devices)
                {
                    if (string.IsNullOrEmpty(device.Code))
                    {
                        throw new InvalidOperationException("Không thể tạo mã thiết bị.");
                    }

                    await _repository.AddAsync(device);
                }

                await _unitOfWork.SaveChangesAsync();
            });

            await InvalidateAllDeviceCache();

            var deviceResponses = devices.Select(d => _mapper.Map<DeviceDetailResponse>(d)).ToList();

            return BaseResponse<List<DeviceDetailResponse>>.SuccessResult(
                deviceResponses,
                $"Đã tạo thành công {devices.Count} thiết bị"
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi tạo batch thiết bị");
            return BaseResponse<List<DeviceDetailResponse>>.ErrorResult("Lỗi khi tạo thiết bị: " + ex.Message);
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

            if (device.UserDevices != null && device.UserDevices.Any(ud => !ud.IsDeleted))
            {
                return BaseResponse<DeviceDetailResponse>.ErrorResult(
                    "Không thể cập nhật thiết bị đã được phân công cho khách hàng. Vui lòng gỡ bỏ phân công trước khi cập nhật.");
            }

            var currentStatus = device.Status;
            bool isSpecialStatus = (currentStatus == DeviceStatus.INSTALLED ||
                                    currentStatus == DeviceStatus.PENDING_INSTALLATION ||
                                    currentStatus == DeviceStatus.PENDING_REQUEST);

            if (request.Status.HasValue && isSpecialStatus)
            {
                if (request.Status.Value != currentStatus)
                {
                    if (currentStatus == DeviceStatus.INSTALLED)
                        return BaseResponse<DeviceDetailResponse>.ErrorResult(
                            "Không thể thay đổi trạng thái của thiết bị đã được lắp đặt");

                    if (currentStatus == DeviceStatus.PENDING_INSTALLATION)
                        return BaseResponse<DeviceDetailResponse>.ErrorResult(
                            "Không thể thay đổi trạng thái của thiết bị đang trong quá trình lắp đặt");

                    if (currentStatus == DeviceStatus.PENDING_REQUEST)
                        return BaseResponse<DeviceDetailResponse>.ErrorResult(
                            "Không thể thay đổi trạng thái của thiết bị đã được phân công");
                }
            }
            else if (request.Status.HasValue && !isSpecialStatus)
            {
                if (!IsValidStatusTransition(device.Status, request.Status.Value))
                {
                    return BaseResponse<DeviceDetailResponse>.ErrorResult(
                        $"Không thể chuyển trạng thái từ {device.Status} sang {request.Status.Value}");
                }
            }

            if (device.SerialNumber != request.SerialNumber &&
                await _repository.GetQueryable()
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

            _mapper.Map(request, device);

            if (isSpecialStatus)
            {
                device.Status = currentStatus;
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

    public async Task<BaseResponse<DeviceDetailResponse>> ConfirmDeviceInstallationAsync(Guid deviceId)
    {
        try
        {
            if (!IsUserAdmin())
            {
                return BaseResponse<DeviceDetailResponse>.ErrorResult("Chỉ ADMIN mới có thể xác nhận lắp đặt thiết bị");
            }

            var device = await _repository.GetQueryable()
                .FirstOrDefaultAsync(d => d.Id == deviceId && !d.IsDeleted);

            if (device == null)
                return BaseResponse<DeviceDetailResponse>.ErrorResult("Không tìm thấy thiết bị");

            if (device.Status != DeviceStatus.PENDING_INSTALLATION)
                return BaseResponse<DeviceDetailResponse>.ErrorResult(
                    "Chỉ thiết bị ở trạng thái chờ lắp đặt mới có thể xác nhận lắp đặt");

            device.Status = DeviceStatus.INSTALLED;
            device.LastUpdatedDate = GetLocalTime();
            device.LastUpdatedBy = await GetAdminRoleName();

            await _repository.UpdateAsync(device);

            var adminUser = await GetAdminUser();
            if (adminUser != null)
            {
                var customerDevices = await _repository.GetQueryable()
                    .Where(d => d.SerialNumber == device.SerialNumber &&
                                d.UserID != adminUser.Id &&
                                !d.IsDeleted)
                    .ToListAsync();

                foreach (var customerDevice in customerDevices)
                {
                    customerDevice.Status = DeviceStatus.INSTALLED;
                    customerDevice.LastUpdatedDate = GetLocalTime();
                    customerDevice.LastUpdatedBy = await GetAdminRoleName();
                    await _repository.UpdateAsync(customerDevice);
                    await InvalidateCache(GetItemCacheKey(customerDevice.Id));
                }
            }

            var result = await _unitOfWork.SaveChangesAsync();
            if (!result)
                return BaseResponse<DeviceDetailResponse>.ErrorResult("Lỗi khi xác nhận lắp đặt thiết bị");

            await InvalidateCache(GetAllItemsCacheKey());
            await InvalidateCache(GetItemCacheKey(deviceId));
            await InvalidatePagedCache();

            var updatedDevice = await GetByIdAsync(deviceId);
            return BaseResponse<DeviceDetailResponse>.SuccessResult(
                updatedDevice.Data,
                "Xác nhận lắp đặt thiết bị thành công"
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi xác nhận lắp đặt thiết bị với ID {Id}", deviceId);
            return BaseResponse<DeviceDetailResponse>.ErrorResult("Lỗi khi xác nhận lắp đặt thiết bị");
        }
    }

    public async Task<BaseResponse<DeviceDetailResponse>> MoveDeviceToMaintenanceAsync(Guid deviceId)
    {
        try
        {
            if (!IsUserAdmin())
            {
                return BaseResponse<DeviceDetailResponse>.ErrorResult(
                    "Chỉ ADMIN mới có thể chuyển thiết bị sang chế độ bảo trì");
            }

            var device = await _repository.GetQueryable()
                .FirstOrDefaultAsync(d => d.Id == deviceId && !d.IsDeleted);

            if (device == null)
                return BaseResponse<DeviceDetailResponse>.ErrorResult("Không tìm thấy thiết bị");

            if (device.Status != DeviceStatus.INSTALLED && device.Status != DeviceStatus.AVAILABLE)
                return BaseResponse<DeviceDetailResponse>.ErrorResult(
                    "Chỉ thiết bị đã lắp đặt hoặc có sẵn mới có thể chuyển sang chế độ bảo trì");

            var previousStatus = device.Status;
            device.Status = DeviceStatus.MAINTENANCE;
            device.LastUpdatedDate = GetLocalTime();
            device.LastUpdatedBy = await GetAdminRoleName();

            await _repository.UpdateAsync(device);

            var adminUser = await GetAdminUser();
            if (adminUser != null)
            {
                var customerDevices = await _repository.GetQueryable()
                    .Where(d => d.SerialNumber == device.SerialNumber &&
                                d.UserID != adminUser.Id &&
                                !d.IsDeleted)
                    .ToListAsync();

                foreach (var customerDevice in customerDevices)
                {
                    customerDevice.Status = DeviceStatus.MAINTENANCE;
                    customerDevice.LastUpdatedDate = GetLocalTime();
                    customerDevice.LastUpdatedBy = await GetAdminRoleName();

                    await _repository.UpdateAsync(customerDevice);
                    await InvalidateCache(GetItemCacheKey(customerDevice.Id));

                    var notificationRepo = _unitOfWork.GetRepositoryByEntity<Notification>();
                    var notification = new Notification
                    {
                        UserId = customerDevice.UserID,
                        Title = "Thiết bị chuyển đang trong quá trình bảo trì",
                        Message =
                            $"Thiết bị {customerDevice.DeviceName} (Số sê-ri: {customerDevice.SerialNumber}) đã được chuyển sang chế độ bảo trì. Chúng tôi thành thật xin lỗi vì sự bất tiện này, mong quý khách thông cảm.",
                        CreatedDate = GetLocalTime(),
                        IsRead = false,
                        EndDate = DateTime.Now.AddDays(7)
                    };
                    await notificationRepo.AddAsync(notification);
                }
            }

            var result = await _unitOfWork.SaveChangesAsync();
            if (!result)
                return BaseResponse<DeviceDetailResponse>.ErrorResult("Lỗi khi chuyển thiết bị sang chế độ bảo trì");

            await InvalidateCache(GetAllItemsCacheKey());
            await InvalidateCache(GetItemCacheKey(deviceId));
            await InvalidatePagedCache();

            var updatedDevice = await GetByIdAsync(deviceId);
            return BaseResponse<DeviceDetailResponse>.SuccessResult(
                updatedDevice.Data,
                "Chuyển thiết bị sang chế độ bảo trì thành công"
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi chuyển thiết bị sang chế độ bảo trì với ID {Id}", deviceId);
            return BaseResponse<DeviceDetailResponse>.ErrorResult("Lỗi khi chuyển thiết bị sang chế độ bảo trì");
        }
    }

    public async Task<BaseResponse<DeviceDetailResponse>> RestoreDeviceFromMaintenanceAsync(Guid deviceId)
    {
        try
        {
            if (!IsUserAdmin())
            {
                return BaseResponse<DeviceDetailResponse>.ErrorResult(
                    "Chỉ ADMIN mới có thể khôi phục thiết bị từ chế độ bảo trì");
            }

            var device = await _repository.GetQueryable()
                .FirstOrDefaultAsync(d => d.Id == deviceId && !d.IsDeleted);

            if (device == null)
                return BaseResponse<DeviceDetailResponse>.ErrorResult("Không tìm thấy thiết bị");

            if (device.Status != DeviceStatus.MAINTENANCE)
                return BaseResponse<DeviceDetailResponse>.ErrorResult(
                    "Chỉ thiết bị đang bảo trì mới có thể được khôi phục");

            DeviceStatus newStatus = DeviceStatus.INSTALLED; //

            var wasInstalled = await _unitOfWork.GetRepositoryByEntity<GateDevice>().GetQueryable()
                .AnyAsync(gd => gd.DeviceID == deviceId && !gd.IsDeleted);

            if (wasInstalled)
            {
                newStatus = DeviceStatus.INSTALLED;
            }

            device.Status = newStatus;
            device.LastUpdatedDate = GetLocalTime();
            device.LastUpdatedBy = await GetAdminRoleName();

            await _repository.UpdateAsync(device);


            var adminUser = await GetAdminUser();
            if (adminUser != null)
            {
                var customerDevices = await _repository.GetQueryable()
                    .Where(d => d.SerialNumber == device.SerialNumber &&
                                d.UserID != adminUser.Id &&
                                !d.IsDeleted)
                    .ToListAsync();

                foreach (var customerDevice in customerDevices)
                {
                    customerDevice.Status = newStatus;
                    customerDevice.LastUpdatedDate = GetLocalTime();
                    customerDevice.LastUpdatedBy = await GetAdminRoleName();

                    await _repository.UpdateAsync(customerDevice);
                    await InvalidateCache(GetItemCacheKey(customerDevice.Id));

                    var notificationRepo = _unitOfWork.GetRepositoryByEntity<Notification>();
                    var notification = new Notification
                    {
                        UserId = customerDevice.UserID,
                        Title = "Thiết bị đã được khôi phục",
                        Message =
                            $"Thiết bị {customerDevice.DeviceName} (Số sê-ri: {customerDevice.SerialNumber}) đã được khôi phục từ chế độ bảo trì và sẵn sàng sử dụng.",
                        CreatedDate = GetLocalTime(),
                        IsRead = false,
                        EndDate = DateTime.Now.AddDays(7)
                    };
                    await notificationRepo.AddAsync(notification);
                }
            }

            var result = await _unitOfWork.SaveChangesAsync();
            if (!result)
                return BaseResponse<DeviceDetailResponse>.ErrorResult("Lỗi khi khôi phục thiết bị từ chế độ bảo trì");

            await InvalidateCache(GetAllItemsCacheKey());
            await InvalidateCache(GetItemCacheKey(deviceId));
            await InvalidatePagedCache();

            var updatedDevice = await GetByIdAsync(deviceId);
            return BaseResponse<DeviceDetailResponse>.SuccessResult(
                updatedDevice.Data,
                "Khôi phục thiết bị từ chế độ bảo trì thành công"
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi khôi phục thiết bị từ chế độ bảo trì với ID {Id}", deviceId);
            return BaseResponse<DeviceDetailResponse>.ErrorResult("Lỗi khi khôi phục thiết bị từ chế độ bảo trì");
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
                .ToDictionary(g => g.Key, g => g.Count());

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
            var assignedDeviceDetails = new List<DeviceAssignmentDetailsForEmail>();

            foreach (var request in requests)
            {
                var device = await deviceRepo.GetQueryable()
                    .FirstOrDefaultAsync(d => d.Id == request.DeviceId && d.UserID == adminUser.Id && !d.IsDeleted);

                if (device == null)
                {
                    return BaseResponse<DeviceDetailResponse>.ErrorResult(
                        $"Không tìm thấy thiết bị với ID {request.DeviceId}");
                }

                if (device.Status == DeviceStatus.PENDING_REQUEST ||
                    device.Status == DeviceStatus.PENDING_INSTALLATION ||
                    device.Status == DeviceStatus.INSTALLED)
                {
                    return BaseResponse<DeviceDetailResponse>.ErrorResult(
                        $"Không thể phân công thiết bị ở trạng thái {device.Status}");
                }

                if (device.Status == DeviceStatus.INACTIVE ||
                    device.Status == DeviceStatus.MAINTENANCE)
                {
                    return BaseResponse<DeviceDetailResponse>.ErrorResult(
                        $"Không thể phân công thiết bị ở trạng thái {device.Status}");
                }
            }

            await _unitOfWork.ExecuteInTransactionAsync(async () =>
            {
                foreach (var request in requests)
                {
                    var device = await deviceRepo.GetQueryable()
                        .FirstOrDefaultAsync(d => d.Id == request.DeviceId && d.UserID == adminUser.Id && !d.IsDeleted);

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
                            Status = DeviceStatus.PENDING_REQUEST,
                            CreatedBy = adminRoleName,
                            CreatedDate = now,
                            Code = device.Code,
                            GateDevices = new List<GateDevice>()
                        };
                        await deviceRepo.AddAsync(customerDevice);
                    }
                    else
                    {
                        customerDevice.LastUpdatedDate = now;
                        customerDevice.LastUpdatedBy = adminRoleName;
                        customerDevice.Status = DeviceStatus.PENDING_REQUEST;
                        await deviceRepo.UpdateAsync(customerDevice);
                    }

                    device.LastUpdatedDate = now;
                    device.LastUpdatedBy = adminRoleName;
                    device.Status = DeviceStatus.PENDING_REQUEST;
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
                            AssignmentDate = now,
                            CreatedBy = adminRoleName,
                            CreatedDate = now
                        };
                        await userDeviceRepo.AddAsync(userDevice);
                    }
                    else
                    {
                        userDevice.LastUpdatedDate = now;
                        userDevice.LastUpdatedBy = adminRoleName;
                        await userDeviceRepo.UpdateAsync(userDevice);
                    }

                    devicesToAssign.Add(customerDevice);
                    var company = companies.First(c => c.Id == request.CompanyId);
                    assignmentResults.Add(
                        $"Đã gán thiết bị {device.DeviceName} cho công ty {company.CompanyName}");

                    assignedDeviceDetails.Add(new DeviceAssignmentDetailsForEmail
                    {
                        DeviceName = device.DeviceName,
                        SerialNumber = device.SerialNumber,
                        DeviceCode = customerDevice.Code,
                        DeviceModel = device.Model
                    });

                    var notificationRepo = _unitOfWork.GetRepositoryByEntity<Notification>();
                    var notification = new Notification
                    {
                        UserId = customerUser.Id,
                        Title = "Thiết Bị Mới Được Phân Công",
                        Message = $"Thiết bị {device.DeviceName} (Mã: {customerDevice.Code}) " +
                                  $"đã được phân công cho công ty {company.CompanyName}. " +
                                  $"Vui lòng kiểm tra chi tiết.",
                        CreatedDate = GetLocalTime(),
                        IsRead = false,
                        EndDate = now.AddDays(7)
                    };
                    await notificationRepo.AddAsync(notification);
                }

                await _unitOfWork.SaveChangesAsync();

                var assignedCompany = companies.First();
                await _emailService.SendDeviceAssignmentEmailAsync(
                    customerUser.Email,
                    customerUser.PersonName,
                    assignedCompany.Organization.OrganizationName,
                    assignedCompany.CompanyName,
                    assignedDeviceDetails
                );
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

            if (batchRequest.Count > 1)
                return BaseResponse<DeviceDetailResponse>.ErrorResult("Chỉ được phân công một thiết bị cho mỗi cổng");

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

            var gateBasicInfo = await _gateRepository.GetQueryable()
                .Where(g => g.Id == gateId && !g.IsDeleted)
                .Select(g => new
                {
                    Gate = new
                    {
                        g.Id,
                        g.GateName,
                        g.Status,
                    },
                    GateDevices = g.GateDevices.Count(gd => !gd.IsDeleted)
                })
                .FirstOrDefaultAsync();

            if (gateBasicInfo == null)
                return BaseResponse<DeviceDetailResponse>.ErrorResult("Không tìm thấy cổng");

            if (gateBasicInfo.Gate.Status != GateStatus.ACTIVE)
                return BaseResponse<DeviceDetailResponse>.ErrorResult(
                    $"Cổng {gateBasicInfo.Gate.GateName} không hoạt động");

            if (gateBasicInfo.GateDevices > 0)
                return BaseResponse<DeviceDetailResponse>.ErrorResult(
                    $"Cổng {gateBasicInfo.Gate.GateName} đã có thiết bị được gán. Vui lòng gỡ bỏ thiết bị hiện tại trước khi gán thiết bị mới.");

            var roomGateInfo = await _unitOfWork.GetRepositoryByEntity<RoomGate>().GetQueryable()
                .Where(rg => rg.GateID == gateId && !rg.IsDeleted)
                .Select(rg => new
                {
                    RoomId = rg.RoomID,
                    CompanyId = rg.Room.Location.CompanyID,
                    CompanyName = rg.Room.Location.Company.CompanyName,
                    OrganizationId = rg.Room.Location.Company.OrganizationID,
                    OrganizationUserId = rg.Room.Location.Company.Organization.UserID,
                    RoomNumber = rg.Room.RoomNumber,
                    Floor = rg.Room.Floor,
                    Address = rg.Room.Location.Address,
                    City = rg.Room.Location.City,
                    District = rg.Room.Location.District
                })
                .FirstOrDefaultAsync();

            if (roomGateInfo == null)
                return BaseResponse<DeviceDetailResponse>.ErrorResult("Cổng chưa được gán cho phòng hoặc công ty");

            if (roomGateInfo.OrganizationUserId != currentUserId)
                return BaseResponse<DeviceDetailResponse>.ErrorResult("Cổng không thuộc về tổ chức của bạn");

            var deviceIds = batchRequest.Select(r => r.DeviceID).Distinct().ToList();
            var devices = await _repository.GetQueryable()
                .Where(d => deviceIds.Contains(d.Id) && !d.IsDeleted && d.UserID == currentUserId)
                .Select(d => new
                {
                    d.Id,
                    d.DeviceName,
                    d.Status,
                    d.CompanyID,
                    CurrentGateDevices = d.GateDevices
                        .Where(gd => !gd.IsDeleted)
                        .Select(gd => new
                        {
                            GateId = gd.GateID,
                            StartDate = gd.StartDate,
                            EndDate = gd.EndDate
                        })
                        .ToList()
                })
                .ToListAsync();

            if (devices.Count != deviceIds.Count)
                return BaseResponse<DeviceDetailResponse>.ErrorResult("Không tìm thấy một hoặc nhiều thiết bị");

            foreach (var device in devices)
            {
                if (device.CompanyID != roomGateInfo.CompanyId)
                {
                    return BaseResponse<DeviceDetailResponse>.ErrorResult(
                        $"Thiết bị {device.DeviceName} thuộc về công ty khác. Không thể phân công thiết bị giữa các phòng của các công ty khác nhau.");
                }

                if (device.Status == DeviceStatus.INACTIVE ||
                    device.Status == DeviceStatus.MAINTENANCE)
                {
                    return BaseResponse<DeviceDetailResponse>.ErrorResult(
                        $"Thiết bị {device.DeviceName} đang ở trạng thái {device.Status} và không thể được lắp đặt");
                }

                var existingGateDevice = device.CurrentGateDevices.FirstOrDefault();
                if (existingGateDevice != null)
                {
                    if (existingGateDevice.GateId != gateId)
                    {
                        return BaseResponse<DeviceDetailResponse>.ErrorResult(
                            $"Thiết bị {device.DeviceName} đã được phân công cho cổng khác");
                    }

                    if (existingGateDevice.EndDate < DateTime.Now)
                    {
                        continue;
                    }
                }
            }

            var activeOrder = await _unitOfWork.GetRepositoryByEntity<Order>().GetQueryable()
                .Where(o => o.CompanyId == roomGateInfo.CompanyId &&
                            o.OrderStatus == OrderStatus.COMPLETED &&
                            !o.IsDeleted)
                .OrderByDescending(o => o.CreatedDate)
                .Select(o => new
                {
                    o.Id,
                    o.EndDate,
                    o.TotalDevices
                })
                .FirstOrDefaultAsync();

            if (activeOrder == null)
                return BaseResponse<DeviceDetailResponse>.ErrorResult(
                    "Không tìm thấy gói dịch vụ hoạt động cho công ty này");

            DateTime? orderEndDate = activeOrder.EndDate;
            if (!orderEndDate.HasValue)
                return BaseResponse<DeviceDetailResponse>.ErrorResult("Không xác định được thời hạn của đơn hàng");

            var deviceCount = batchRequest.Count;
            var subscriptionLimits = await CheckSubscriptionDeviceLimit(roomGateInfo.CompanyId, deviceCount);
            if (!subscriptionLimits.Success)
                return BaseResponse<DeviceDetailResponse>.ErrorResult(subscriptionLimits.Message);

            var currentGateAssignmentsCount = gateBasicInfo.GateDevices;

            var deviceAssignmentRepo = _unitOfWork.GetRepositoryByEntity<GateDevice>();
            var now = GetLocalTime();

            var devicesToUpdate = await _repository.GetQueryable()
                .Where(d => deviceIds.Contains(d.Id))
                .ToListAsync();

            await _unitOfWork.ExecuteInTransactionAsync(async () =>
            {
                foreach (var device in devicesToUpdate)
                {
                    var request = batchRequest.First(r => r.DeviceID == device.Id);

                    var newAssignment = new GateDevice
                    {
                        DeviceID = device.Id,
                        GateID = gateId,
                        StartDate = request.StartDate,
                        EndDate = orderEndDate,
                        InstalledBy = userPersonName,
                        CreatedBy = userPersonName,
                        CreatedDate = now
                    };
                    await deviceAssignmentRepo.AddAsync(newAssignment);

                    device.Status = DeviceStatus.PENDING_INSTALLATION;
                    device.LastUpdatedDate = now;
                    device.LastUpdatedBy = userPersonName;
                    await _repository.UpdateAsync(device);

                    var adminUser = await GetAdminUser();
                    if (adminUser != null)
                    {
                        var adminDevice = await _repository.GetQueryable()
                            .FirstOrDefaultAsync(d => d.SerialNumber == device.SerialNumber &&
                                                      d.UserID == adminUser.Id &&
                                                      !d.IsDeleted);

                        if (adminDevice != null)
                        {
                            adminDevice.Status = DeviceStatus.PENDING_INSTALLATION;
                            adminDevice.LastUpdatedDate = now;
                            adminDevice.LastUpdatedBy = userPersonName;
                            await _repository.UpdateAsync(adminDevice);

                            await InvalidateCache(GetItemCacheKey(adminDevice.Id));
                        }
                    }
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

                var deviceNames = devices.Select(d => d.DeviceName).ToList();
                var deviceNamesStr = string.Join(", ", deviceNames);

                var notification = new Notification
                {
                    UserId = adminUser.Id,
                    Title = "Yêu cầu lắp đặt thiết bị",
                    Message =
                        $"Khách hàng đã lắp đặt thiết bị {deviceNamesStr} cho cổng {gateBasicInfo.Gate.GateName} tại phòng {roomGateInfo.RoomNumber}, tầng {roomGateInfo.Floor}, {roomGateInfo.Address}, {roomGateInfo.District}, {roomGateInfo.City}, bắt đầu từ ngày {startDate:dd/MM/yyyy}.",
                    CreatedDate = GetLocalTime(),
                    IsRead = false,
                    EndDate = now.AddDays(7)
                };
                await notificationRepo.AddAsync(notification);
                await _unitOfWork.SaveChangesAsync();
            }

            return BaseResponse<DeviceDetailResponse>.SuccessResult(
                null,
                $"Phân công thiết bị cho cổng {gateBasicInfo.Gate.GateName} thành công."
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

            if (device.Status == DeviceStatus.MAINTENANCE)
            {
                return BaseResponse<UnassignDeviceFromGateResponse>.ErrorResult(
                    "Không thể gỡ bỏ thiết bị đang trong trạng thái bảo trì khỏi cổng. Vui lòng liên hệ quản trị viên để được hỗ trợ.");
            }

            var deviceAssignment = device.GateDevices
                .FirstOrDefault(da => da.GateID == request.GateId && !da.IsDeleted);

            if (deviceAssignment == null)
            {
                return BaseResponse<UnassignDeviceFromGateResponse>.ErrorResult(
                    "Thiết bị này chưa được phân công cho cổng này");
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

            var roomGateInfo = await _unitOfWork.GetRepositoryByEntity<RoomGate>().GetQueryable()
                .Where(rg => rg.GateID == request.GateId && !rg.IsDeleted)
                .Select(rg => new
                {
                    RoomNumber = rg.Room.RoomNumber,
                    Floor = rg.Room.Floor,
                    Address = rg.Room.Location.Address,
                    District = rg.Room.Location.District,
                    City = rg.Room.Location.City,
                    CompanyName = rg.Room.Location.Company.CompanyName
                })
                .FirstOrDefaultAsync();

            var deviceAssignmentRepo = _unitOfWork.GetRepositoryByEntity<GateDevice>();
            var now = GetLocalTime();

            await _unitOfWork.ExecuteInTransactionAsync(async () =>
            {
                deviceAssignment.IsDeleted = true;
                deviceAssignment.LastUpdatedDate = now;
                deviceAssignment.LastUpdatedBy = userPersonName;
                await deviceAssignmentRepo.UpdateAsync(deviceAssignment);

                device.Status = DeviceStatus.PENDING_REQUEST;
                device.LastUpdatedDate = now;
                device.LastUpdatedBy = userPersonName;
                await _repository.UpdateAsync(device);

                var adminUser = await GetAdminUser();
                if (adminUser != null)
                {
                    var adminDevice = await _repository.GetQueryable()
                        .FirstOrDefaultAsync(d => d.SerialNumber == device.SerialNumber &&
                                                  d.UserID == adminUser.Id &&
                                                  !d.IsDeleted);

                    if (adminDevice != null)
                    {
                        adminDevice.Status = DeviceStatus.PENDING_REQUEST;
                        adminDevice.LastUpdatedDate = now;
                        adminDevice.LastUpdatedBy = userPersonName;
                        await _repository.UpdateAsync(adminDevice);
                        await InvalidateCache(GetItemCacheKey(adminDevice.Id));
                    }

                    var notificationRepo = _unitOfWork.GetRepositoryByEntity<Notification>();

                    var notification = new Notification
                    {
                        UserId = adminUser.Id,
                        Title = "Thiết bị đã được gỡ bỏ khỏi cổng",
                        Message =
                            $"Khách hàng {userPersonName} đã gỡ bỏ thiết bị {device.DeviceName} (Mã: {device.Code}) " +
                            $"khỏi cổng {gate.GateName} tại phòng {roomGateInfo.RoomNumber}, tầng {roomGateInfo.Floor}, " +
                            $"{roomGateInfo.Address}, {roomGateInfo.District}, {roomGateInfo.City}, " +
                            $"thuộc công ty {roomGateInfo.CompanyName}.",
                        CreatedDate = now,
                        IsRead = false,
                        EndDate = now.AddDays(7)
                    };

                    await notificationRepo.AddAsync(notification);
                }

                await _unitOfWork.SaveChangesAsync();
            });

            await InvalidateCache(GetAllItemsCacheKey(), GetItemCacheKey(request.DeviceId));

            return BaseResponse<UnassignDeviceFromGateResponse>.SuccessResult(
                null,
                $"Đã gỡ bỏ thiết bị khỏi cổng thành công"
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

            var customerDevice = await _repository.GetQueryable()
                .Include(d => d.GateDevices)
                .Include(d => d.User)
                .FirstOrDefaultAsync(d => d.Id == request.DeviceId && !d.IsDeleted && d.UserID == request.UserID);

            if (customerDevice == null)
            {
                return BaseResponse<UnassignDeviceFromCustomerResponse>.ErrorResult("Không tìm thấy thiết bị");
            }

            if (customerDevice.GateDevices.Any(gd => !gd.IsDeleted))
            {
                return BaseResponse<UnassignDeviceFromCustomerResponse>.ErrorResult(
                    "Không thể gỡ bỏ thiết bị đang được khách hàng gắn vào cổng. Vui lòng liên hệ khách hàng gỡ bỏ khỏi các cổng trước");
            }

            var originalSerialNumber = customerDevice.SerialNumber;
            var adminUser = await GetAdminUser();
            if (adminUser == null)
            {
                return BaseResponse<UnassignDeviceFromCustomerResponse>.ErrorResult("Không tìm thấy người dùng ADMIN");
            }

            var adminDevice = await _repository.GetQueryable()
                .FirstOrDefaultAsync(d =>
                    d.SerialNumber == originalSerialNumber && d.UserID == adminUser.Id && !d.IsDeleted);

            if (adminDevice == null)
            {
                return BaseResponse<UnassignDeviceFromCustomerResponse>.ErrorResult(
                    "Không tìm thấy thiết bị gốc của admin với cùng số serial");
            }

            var userDeviceRepo = _unitOfWork.GetRepositoryByEntity<UserDevice>();
            var userDevice = await userDeviceRepo.GetQueryable()
                .FirstOrDefaultAsync(ud =>
                    ud.DeviceID == adminDevice.Id &&
                    ud.UserID == request.UserID &&
                    !ud.IsDeleted);

            if (userDevice == null)
            {
                return BaseResponse<UnassignDeviceFromCustomerResponse>.ErrorResult(
                    "Không tìm thấy bản ghi phân công thiết bị cho khách hàng");
            }

            var now = GetLocalTime();
            var adminRoleName = await GetAdminRoleName();

            await _unitOfWork.ExecuteInTransactionAsync(async () =>
            {
                customerDevice.IsDeleted = true;
                customerDevice.LastUpdatedDate = now;
                customerDevice.LastUpdatedBy = adminRoleName;
                await _repository.UpdateAsync(customerDevice);

                userDevice.IsDeleted = true;
                userDevice.LastUpdatedDate = now;
                userDevice.LastUpdatedBy = adminRoleName;
                await userDeviceRepo.UpdateAsync(userDevice);

                adminDevice.Status = DeviceStatus.AVAILABLE;
                adminDevice.LastUpdatedDate = now;
                adminDevice.LastUpdatedBy = adminRoleName;
                await _repository.UpdateAsync(adminDevice);

                await _unitOfWork.SaveChangesAsync();
            });

            await InvalidateAllDeviceCache();

            var customerName = customerDevice.User?.PersonName ?? "khách hàng";

            return BaseResponse<UnassignDeviceFromCustomerResponse>.SuccessResult(
                null,
                $"Đã gỡ bỏ thiết bị {customerDevice.DeviceName} ({customerDevice.SerialNumber}) khỏi {customerName} thành công"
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
                    EF.Functions.Like(d.Code ?? "", $"%{searchTerm}%") ||
                    EF.Functions.Like(d.Manufacturer ?? "", $"%{searchTerm}%") ||
                    EF.Functions.Like(d.Model ?? "", $"%{searchTerm}%");
    }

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

            var deviceCount = await _repository.GetQueryable()
                .CountAsync(d => d.CompanyID == companyId && d.UserID == userId && !d.IsDeleted);

            return deviceCount;
        }
        catch (UnauthorizedAccessException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi đếm số thiết bị đã phân công cho công ty {CompanyId}", companyId);
            return 0;
        }
    }

    private async Task<int> GetTotalAssignedDevicesForCompany(Guid companyId)
    {
        var deviceRepo = _unitOfWork.GetRepositoryByEntity<Device>();

        var deviceCount = await deviceRepo.GetQueryable()
            .AsNoTracking()
            .CountAsync(d => d.CompanyID == companyId && !d.IsDeleted);

        return deviceCount;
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
            "code" => isDescending
                ? query.OrderByDescending(d => d.Code)
                : query.OrderBy(d => d.Code),
            "model" => isDescending
                ? query.OrderByDescending(d => d.Model)
                : query.OrderBy(d => d.Model),
            "status" => isDescending
                ? query.OrderByDescending(d => d.Status)
                : query.OrderBy(d => d.Status),
            "manufacturedate" => isDescending
                ? query.OrderByDescending(d => d.ManufactureDate)
                : query.OrderBy(d => d.ManufactureDate),
            "createddate" => isDescending
                ? query.OrderByDescending(d => d.CreatedDate)
                : query.OrderBy(d => d.CreatedDate),
            _ => query.OrderByDescending(d => d.CreatedDate)
        };
    }

    private string GenerateDeviceCode(string prefix, int sequence, int length = 6)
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

    private async Task<DeviceAssignedByAdminResponse> GetDetailedInstallationInfoAsync(Guid deviceId)
    {
        try
        {
            var adminUser = await GetAdminUser();
            if (adminUser == null)
            {
                _logger.LogWarning("Không tìm thấy người dùng ADMIN khi lấy thông tin lắp đặt");
                return null;
            }

            var adminDeviceQuery = await _repository.GetQueryable()
                .Where(d => d.Id == deviceId && d.UserID == adminUser.Id && !d.IsDeleted)
                .Select(d => new { d.Id, d.SerialNumber })
                .FirstOrDefaultAsync();

            string serialNumber;
            if (adminDeviceQuery == null)
            {
                var customerDeviceQuery = await _repository.GetQueryable()
                    .Where(d => d.Id == deviceId && !d.IsDeleted)
                    .Select(d => new { d.SerialNumber })
                    .FirstOrDefaultAsync();

                if (customerDeviceQuery == null)
                    return null;

                serialNumber = customerDeviceQuery.SerialNumber;

                var adminDeviceCheck = await _repository.GetQueryable()
                    .Where(d => d.SerialNumber == serialNumber && d.UserID == adminUser.Id && !d.IsDeleted)
                    .Select(d => d.Id)
                    .FirstOrDefaultAsync();

                if (adminDeviceCheck == Guid.Empty)
                    return null;
            }
            else
            {
                serialNumber = adminDeviceQuery.SerialNumber;
            }

            var customerDeviceInfo = await _repository.GetQueryable()
                .Where(d => d.SerialNumber == serialNumber &&
                            d.UserID != adminUser.Id &&
                            d.User.UserRoles.Any(ur => ur.Role.RoleName == "CUSTOMER") &&
                            !d.IsDeleted)
                .Select(d => new
                {
                    Device = new
                    {
                        d.Id,
                        d.DeviceName,
                        d.Code,
                        d.SerialNumber,
                        d.Model,
                        d.CompanyID
                    },
                    User = new
                    {
                        UserId = d.User.Id,
                        PersonName = d.User.PersonName,
                        Email = d.User.Email,
                    },
                    Company = d.Company,
                    Organization = d.Company.Organization
                })
                .FirstOrDefaultAsync();

            if (customerDeviceInfo == null)
                return null;

            var gateDevices = await _unitOfWork.GetRepositoryByEntity<GateDevice>().GetQueryable()
                .Where(gd => gd.DeviceID == customerDeviceInfo.Device.Id && !gd.IsDeleted)
                .Select(gd => new
                {
                    StartDate = gd.StartDate,
                    GateId = gd.Gate.Id,
                    GateName = gd.Gate.GateName,
                    RoomId = gd.Gate.RoomGates
                        .Where(rg => !rg.IsDeleted)
                        .Select(rg => rg.RoomID)
                        .FirstOrDefault(),
                    RoomName = gd.Gate.RoomGates
                        .Where(rg => !rg.IsDeleted)
                        .Select(rg => rg.Room.Description)
                        .FirstOrDefault(),
                    Floor = gd.Gate.RoomGates
                        .Where(rg => !rg.IsDeleted)
                        .Select(rg => rg.Room.Floor)
                        .FirstOrDefault(),
                    RoomNumber = gd.Gate.RoomGates
                        .Where(rg => !rg.IsDeleted)
                        .Select(rg => rg.Room.RoomNumber)
                        .FirstOrDefault(),
                    LocationId = gd.Gate.RoomGates
                        .Where(rg => !rg.IsDeleted)
                        .Select(rg => rg.Room.LocationID)
                        .FirstOrDefault(),
                    Address = gd.Gate.RoomGates
                        .Where(rg => !rg.IsDeleted)
                        .Select(rg => rg.Room.Location.Address)
                        .FirstOrDefault(),
                    City = gd.Gate.RoomGates
                        .Where(rg => !rg.IsDeleted)
                        .Select(rg => rg.Room.Location.City)
                        .FirstOrDefault(),
                    District = gd.Gate.RoomGates
                        .Where(rg => !rg.IsDeleted)
                        .Select(rg => rg.Room.Location.District)
                        .FirstOrDefault()
                })
                .ToListAsync();

            var installationDates = gateDevices.Select(gd => new InstallationInfo
            {
                StartDate = gd.StartDate,
                GateId = gd.GateId,
                GateName = gd.GateName,
                RoomId = gd.RoomId,
                RoomName = gd.RoomName ?? string.Empty,
                Floor = gd.Floor ?? string.Empty,
                RoomNumber = gd.RoomNumber ?? string.Empty,
                LocationId = gd.LocationId,
                Address = gd.Address ?? string.Empty,
                City = gd.City ?? string.Empty,
                District = gd.District ?? string.Empty
            }).ToList();

            var detailedInfo = new DeviceAssignedByAdminResponse
            {
                DeviceId = customerDeviceInfo.Device.Id,
                DeviceName = customerDeviceInfo.Device.DeviceName,
                Code = customerDeviceInfo.Device.Code,
                SerialNumber = customerDeviceInfo.Device.SerialNumber,
                Model = customerDeviceInfo.Device.Model,
                CompanyId = customerDeviceInfo.Device.CompanyID,
                CustomerInfo = new CustomerInfoResponse
                {
                    UserId = customerDeviceInfo.User.UserId,
                    PersonName = customerDeviceInfo.User.PersonName,
                    Email = customerDeviceInfo.User.Email,
                    OrganizationId = customerDeviceInfo.Organization?.Id ?? Guid.Empty,
                    OrganizationName = customerDeviceInfo.Organization?.OrganizationName ?? string.Empty,
                    CompanyId = customerDeviceInfo.Device.CompanyID,
                    CompanyName = customerDeviceInfo.Company?.CompanyName ?? string.Empty
                },
                InstallationDates = installationDates
            };

            return detailedInfo;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi lấy thông tin lắp đặt chi tiết cho thiết bị {Id}", deviceId);
            return null;
        }
    }

    private bool IsValidStatusTransition(DeviceStatus currentStatus, DeviceStatus newStatus)
    {
        if (currentStatus == newStatus)
            return true;

        switch (currentStatus)
        {
            case DeviceStatus.AVAILABLE:
                return newStatus == DeviceStatus.INACTIVE ||
                       newStatus == DeviceStatus.MAINTENANCE;

            case DeviceStatus.PENDING_REQUEST:
                return false;

            case DeviceStatus.PENDING_INSTALLATION:
                return newStatus == DeviceStatus.INSTALLED;

            case DeviceStatus.INSTALLED:
                return newStatus == DeviceStatus.MAINTENANCE;

            case DeviceStatus.MAINTENANCE:
                return newStatus == DeviceStatus.AVAILABLE ||
                       newStatus == DeviceStatus.INACTIVE;

            case DeviceStatus.INACTIVE:
                return newStatus == DeviceStatus.AVAILABLE;

            default:
                return false;
        }
    }

    #endregion
}