using System.Linq.Dynamic.Core;
using System.Security.Cryptography;
using System.Text;
using AutoMapper;
using BusinessLogicLayer.Models.Requests;
using BusinessLogicLayer.Models.Requests.EmployeeRequest;
using BusinessLogicLayer.Models.Responses.AccessLogResponse;
using BusinessLogicLayer.Models.Responses.EmployeeResponse;
using BusinessLogicLayer.ServiceContracts;
using ClosedXML.Excel;
using DataAccessLayer.Entities;
using DataAccessLayer.Enums;
using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.EmployeeResponse;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks.Interfaces;

namespace BusinessLogicLayer.Services;

public class EmployeeService : IEmployeeService
{
    private readonly IMapper _mapper;
    private readonly ILogger<EmployeeService> _logger;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<EmployeeCreateOrUpdateRequest> _validator;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IEmailService _emailService;

    public EmployeeService(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        IValidator<EmployeeCreateOrUpdateRequest> validator,
        IDistributedCache cache,
        IHttpContextAccessor httpContextAccessor,
        IEmailService emailService,
        ILogger<EmployeeService> logger)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _validator = validator;
        _httpContextAccessor = httpContextAccessor;
        _emailService = emailService;
        _logger = logger;
    }

    public async Task<BaseListResponse<EmployeeResponseModel>> GetEmployeesByCompanyIdAsync(int pageNumber,
        int pageSize, string sortBy, string sortDirection, string searchTerm, Guid companyId)
    {
        var employeeRepository = _unitOfWork.GetRepositoryByEntity<Employee>();
        var orderRepository = _unitOfWork.GetRepositoryByEntity<Order>();
        var companyRepository = _unitOfWork.GetRepositoryByEntity<Company>();
        var orgMemberRepository = _unitOfWork.GetRepositoryByEntity<OrganizationMember>();
        var currentUserId = GetCurrentUserId();
        var isAdmin = await IsUserAdmin();
        var currentTime = DateTime.Now;
        var company = await companyRepository.GetQueryable()
            .AsNoTracking()
            .Include(c => c.Organization)
            .FirstOrDefaultAsync(c => c.Id == companyId && !c.IsDeleted);

        if (company == null)
        {
            return BaseListResponse<EmployeeResponseModel>.ErrorResult("Không tìm thấy công ty");
        }

        var organizationId = company.OrganizationID;
        var isOwner = company.Organization?.UserID == currentUserId;

        if (!isAdmin && !isOwner)
        {
            var isMember = await orgMemberRepository.GetQueryable()
                .AnyAsync(m => m.OrganizationId == organizationId
                               && m.UserId == currentUserId
                               && m.IsActive
                               && !m.IsDeleted);

            if (!isMember)
            {
                return BaseListResponse<EmployeeResponseModel>.ErrorResult(
                    "Bạn không có quyền xem danh sách nhân viên của công ty này");
            }
        }

        int? maxEmployeesFromSubscription = null;

        var activeCompletedOrder = await orderRepository.GetQueryable()
            .AsNoTracking()
            .Include(o => o.OrderSubscriptions)
            .ThenInclude(os => os.Subscription)
            .Where(o => o.CompanyId == companyId &&
                        o.OrderStatus == OrderStatus.COMPLETED &&
                        o.StartDate <= currentTime &&
                        o.EndDate >= currentTime)
            .OrderByDescending(o => o.EndDate)
            .FirstOrDefaultAsync();

        if (activeCompletedOrder != null &&
            activeCompletedOrder.OrderSubscriptions != null &&
            activeCompletedOrder.OrderSubscriptions.Any() &&
            activeCompletedOrder.OrderSubscriptions.First().Subscription != null)
        {
            maxEmployeesFromSubscription = activeCompletedOrder.OrderSubscriptions.First().Subscription.MaxEmployees;
        }

        var query = employeeRepository.GetQueryable()
            .Where(e => e.CompanyID == companyId && !e.IsDeleted);

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            query = query.Where(e => e.EmployeeName.Contains(searchTerm) ||
                                     (e.PhoneNumber != null && e.PhoneNumber.Contains(searchTerm)) ||
                                     (e.EmployeeEmail != null && e.EmployeeEmail.Contains(searchTerm)));
        }

        var totalCount = await query.CountAsync();
        if (!string.IsNullOrWhiteSpace(sortBy))
        {
            var validSortColumns = new[]
                { "EmployeeName", "EmployeeEmail", "PhoneNumber", "Status", "Position", "CreatedDate" };
            if (validSortColumns.Contains(sortBy, StringComparer.OrdinalIgnoreCase))
            {
                sortDirection = sortDirection?.ToLower() == "desc" ? "desc" : "asc";
                query = query.OrderBy($"{sortBy} {sortDirection}");
            }
            else
            {
                query = query.OrderByDescending(e => e.CreatedDate);
            }
        }
        else
        {
            query = query.OrderByDescending(e => e.CreatedDate);
        }

        var employeesData = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Include(e => e.EmployeeFaces)
            .Select(e => new EmployeeResponseModel
            {
                Id = e.Id,
                CompanyId = e.CompanyID,
                EmployeeName = e.EmployeeName,
                EmployeeEmail = e.EmployeeEmail,
                PhoneNumber = e.PhoneNumber,
                Status = e.Status,
                Position = e.Position,
                MaxEmployee = maxEmployeesFromSubscription,
                EmployeeFaces = (e.EmployeeFaces != null)
                    ? e.EmployeeFaces.Select(ef => new EmployeeFaceResponse
                    {
                        Id = ef.Id,
                        FaceImageURL = ef.FaceImageURL,
                        Status = ef.Status,
                        CreatedDate = ef.CreatedDate,
                        IsTrainedInModel = ef.IsTrainedInModel,
                        Quality = ef.Quality,
                        ValidFrom = ef.ValidFrom,
                        ValidTo = ef.ValidTo,
                    }).ToList()
                    : new List<EmployeeFaceResponse>()
            })
            .ToListAsync();

        return BaseListResponse<EmployeeResponseModel>.SuccessResult(employeesData, totalCount, pageSize, pageNumber,
            "Lấy danh sách nhân viên thành công"
        );
    }

    public async Task<BaseResponse<EmployeeDetailResponse>> GetByIdAsync(Guid id)
    {
        var repository = _unitOfWork.GetRepositoryByEntity<Employee>();
        var employee = await repository.GetQueryable()
            .AsSplitQuery()
            .Include(e => e.EmployeeFaces)
            .Include(e => e.AccessLogs)
            .ThenInclude(ac => ac.Gate)
            .ThenInclude(g => g.RoomGates)
            .ThenInclude(rg => rg.Room)
            .Include(e => e.EmployeeSchedules.Where(es => !es.IsDeleted && es.ApprovalStatus == ApprovalStatus.NONE))
            .Include(e => e.Company)
            .ThenInclude(c => c.Organization)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (employee == null)
            return BaseResponse<EmployeeDetailResponse>.ErrorResult("Không tìm thấy nhân viên!");
        if (employee.IsDeleted)
            return BaseResponse<EmployeeDetailResponse>.ErrorResult("Nhân viên đã bị xóa!");

        // Kiểm tra quyền xem chi tiết nhân viên
        var currentUserId = GetCurrentUserId();
        var isAdmin = await IsUserAdmin();
        var isOwner = employee.Company.Organization.UserID == currentUserId;

        if (!isAdmin && !isOwner)
        {
            // Kiểm tra người dùng có phải là LocationManager hoặc CompanyManager không
            var isMember = await _unitOfWork.GetRepositoryByEntity<OrganizationMember>().GetQueryable()
                .AnyAsync(m => m.OrganizationId == employee.Company.OrganizationID
                               && m.UserId == currentUserId
                               && m.IsActive
                               && !m.IsDeleted
                               && (m.MemberRole == OrganizationMemberRole.LocationManager
                                   || m.MemberRole == OrganizationMemberRole.CompanyManager));

            if (!isMember)
            {
                return BaseResponse<EmployeeDetailResponse>.ErrorResult(
                    "Bạn không có quyền xem thông tin nhân viên này");
            }
        }

        var response = _mapper.Map<EmployeeDetailResponse>(employee);
        return BaseResponse<EmployeeDetailResponse>.SuccessResult(response, "Lấy thông tin nhân viên thành công");
    }

    public async Task<BaseResponse<EmployeeDetailResponse>> CreateEmployeeAsync(EmployeeCreateOrUpdateRequest request)
    {
        var currentUserId = GetCurrentUserId();
        var isAdmin = await IsUserAdmin();

        var companyInfo = await _unitOfWork.GetRepositoryByEntity<Company>()
            .GetQueryable()
            .Include(c => c.Organization)
            .FirstOrDefaultAsync(c => c.Id == request.CompanyId && !c.IsDeleted);

        if (companyInfo == null)
            return BaseResponse<EmployeeDetailResponse>.ErrorResult("Không tìm thấy công ty");

        var isOwner = companyInfo.Organization.UserID == currentUserId;
        if (!isAdmin && !isOwner)
        {
            var isCompanyManager = await _unitOfWork.GetRepositoryByEntity<OrganizationMember>()
                .GetQueryable()
                .AnyAsync(m =>
                    m.OrganizationId == companyInfo.OrganizationID &&
                    m.UserId == currentUserId &&
                    m.IsActive &&
                    !m.IsDeleted &&
                    m.MemberRole == OrganizationMemberRole.CompanyManager);

            if (!isCompanyManager)
                return BaseResponse<EmployeeDetailResponse>.ErrorResult("Bạn không có quyền tạo nhân viên trong công ty này");
        }

        // 2. Validate request
        var validation = await _validator.ValidateAsync(request);
        if (!validation.IsValid)
        {
            var errors = string.Join(", ", validation.Errors.Select(e => e.ErrorMessage));
            return BaseResponse<EmployeeDetailResponse>.ErrorResult($"Lỗi xác thực: {errors}");
        }

        // 3. Load company with subscriptions & current employees
        var company = await _unitOfWork.GetRepositoryByEntity<Company>()
            .GetQueryable()
            .AsSplitQuery()
            .Include(c => c.Employees)
            .Include(c => c.Orders.Where(o => o.OrderStatus == OrderStatus.COMPLETED && !o.IsDeleted))
                .ThenInclude(o => o.OrderSubscriptions)
                    .ThenInclude(os => os.Subscription)
            .FirstOrDefaultAsync(c => c.Id == request.CompanyId);

        if (company == null)
            return BaseResponse<EmployeeDetailResponse>.ErrorResult("Không tìm thấy công ty!");

        var activeOrder = company.Orders
            .OrderByDescending(o => o.CreatedDate)
            .FirstOrDefault();

        if (activeOrder == null)
            return BaseResponse<EmployeeDetailResponse>.ErrorResult("Công ty chưa có gói dịch vụ hoạt động!");

        var sub = activeOrder.OrderSubscriptions?.FirstOrDefault()?.Subscription;
        if (sub == null)
            return BaseResponse<EmployeeDetailResponse>.ErrorResult("Không tìm thấy thông tin gói dịch vụ!");

        if (company.Employees.Count >= sub.MaxEmployees)
            return BaseResponse<EmployeeDetailResponse>.ErrorResult(
                $"Công ty đã đạt giới hạn {sub.MaxEmployees} nhân viên của gói hiện tại!");

        // 4. Check duplicates
        var empRepo = _unitOfWork.GetRepositoryByEntity<Employee>();
        if (await empRepo.GetQueryable().AnyAsync(e => e.EmployeeEmail == request.EmployeeEmail && !e.IsDeleted))
        {
            return BaseResponse<EmployeeDetailResponse>.ErrorResult(
                $"Nhân viên với email '{request.EmployeeEmail}' đã tồn tại.");
        }

        //var userRepo = _unitOfWork.GetRepositoryByEntity<ApplicationUser>();
        //if (await userRepo.GetQueryable()
        //    .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
        //    .AnyAsync(u =>
        //        u.Email == request.EmployeeEmail &&
        //        u.UserRoles.Any(ur => ur.Role.RoleName.ToLower() == "customer")))
        //{
        //    return BaseResponse<EmployeeDetailResponse>.ErrorResult(
        //        $"Tài khoản với email '{request.EmployeeEmail}' đã tồn tại cho một khách hàng.");
        //}

        var employee = _mapper.Map<Employee>(request);
        employee.Id = Guid.NewGuid();
        employee.CustomerID = currentUserId;
        employee.EmployeeLoginCode = GenerateEmployeeLoginCode();
        employee.CreatedDate = DateTime.Now;
        employee.IsDeleted = false;

        await empRepo.AddAsync(employee);

        // 6. Save changes first
        await _unitOfWork.SaveChangesAsync();

        // 7. Fire‑and‑forget gửi email login code
        _ = Task.Run(async () =>
        {
            try
            {
                await _emailService.SendEmployeeLoginCodeAsync(
                    employee.EmployeeEmail,
                    employee.EmployeeName,
                    employee.EmployeeLoginCode);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send employee login email");
            }
        });

        // 8. Build response
        var responseDto = _mapper.Map<EmployeeDetailResponse>(employee);
        return BaseResponse<EmployeeDetailResponse>.SuccessResult(
            responseDto,
            "Tạo nhân viên thành công và đang gửi email thông tin đăng nhập.");
    }

    public async Task<BaseResponse<EmployeeDetailResponse>> UpdateEmployeeAsync(Guid id,
        EmployeeCreateOrUpdateRequest request)
    {
        // Tìm nhân viên trong hệ thống
        var employeeRepository = _unitOfWork.GetRepositoryByEntity<Employee>();
        var employee = await employeeRepository.GetQueryable()
            .Include(e => e.Company)
            .ThenInclude(c => c.Organization)
            .FirstOrDefaultAsync(e => e.Id == id && !e.IsDeleted);

        if (employee == null)
            return BaseResponse<EmployeeDetailResponse>.ErrorResult(
                "Không tìm thấy nhân viên hoặc nhân viên đã bị xóa!");

        // Kiểm tra quyền cập nhật nhân viên - chỉ Admin, Owner và CompanyManager
        var currentUserId = GetCurrentUserId();
        var isAdmin = await IsUserAdmin();
        var isOwner = employee.Company.Organization.UserID == currentUserId;

        // Kiểm tra xem có phải là CompanyManager không
        var isCompanyManager = false;
        if (!isAdmin && !isOwner)
        {
            isCompanyManager = await _unitOfWork.GetRepositoryByEntity<OrganizationMember>().GetQueryable()
                .AnyAsync(m => m.OrganizationId == employee.Company.OrganizationID
                               && m.UserId == currentUserId
                               && m.IsActive
                               && !m.IsDeleted
                               && m.MemberRole == OrganizationMemberRole.CompanyManager);

            if (!isCompanyManager)
            {
                return BaseResponse<EmployeeDetailResponse>.ErrorResult("Bạn không có quyền cập nhật nhân viên này");
            }
        }

        var validationResult = await _validator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            var errorMessages = string.Join(", ", validationResult.Errors.Select(e => e.ErrorMessage));
            return BaseResponse<EmployeeDetailResponse>.ErrorResult($"Lỗi xác thực: {errorMessages}");
        }

        // Kiểm tra email trùng
        if (employee.EmployeeEmail != request.EmployeeEmail)
        {
            var existingEmployeeWithEmail = await employeeRepository.GetQueryable()
                .FirstOrDefaultAsync(e => e.EmployeeEmail == request.EmployeeEmail && !e.IsDeleted && e.Id != id);

            if (existingEmployeeWithEmail != null)
            {
                return BaseResponse<EmployeeDetailResponse>.ErrorResult(
                    $"Nhân viên với email '{request.EmployeeEmail}' đã tồn tại.");
            }
        }

        _mapper.Map(request, employee);
        employee.LastUpdatedDate = DateTime.Now;
        employeeRepository.UpdateAsync(employee);
        await _unitOfWork.SaveChangesAsync();
        var response = _mapper.Map<EmployeeDetailResponse>(employee);
        return BaseResponse<EmployeeDetailResponse>.SuccessResult(response, "Cập nhật thông tin nhân viên thành công");
    }

    public async Task<BaseResponse<bool>> DeleteEmployeeAsync(Guid id)
    {
        // Tìm nhân viên trong hệ thống
        var employeeRepository = _unitOfWork.GetRepositoryByEntity<Employee>();
        var employee = await employeeRepository.GetQueryable()
            .Include(e => e.EmployeeSchedules)
            .Include(e => e.Company)
            .ThenInclude(c => c.Organization)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (employee == null || employee.IsDeleted)
            return BaseResponse<bool>.ErrorResult("Không tìm thấy nhân viên hoặc nhân viên đã bị xóa!");

        // Kiểm tra quyền xóa nhân viên - chỉ Admin, Owner và CompanyManager
        var currentUserId = GetCurrentUserId();
        var isAdmin = await IsUserAdmin();
        var isOwner = employee.Company.Organization.UserID == currentUserId;

        // Kiểm tra xem có phải là CompanyManager không
        var isCompanyManager = false;
        if (!isAdmin && !isOwner)
        {
            isCompanyManager = await _unitOfWork.GetRepositoryByEntity<OrganizationMember>().GetQueryable()
                .AnyAsync(m => m.OrganizationId == employee.Company.OrganizationID
                               && m.UserId == currentUserId
                               && m.IsActive
                               && !m.IsDeleted
                               && m.MemberRole == OrganizationMemberRole.CompanyManager);

            if (!isCompanyManager)
            {
                return BaseResponse<bool>.ErrorResult("Bạn không có quyền xóa nhân viên này");
            }
        }

        var today = DateTime.Today;
        if (employee.EmployeeSchedules.Any(schedule => schedule.Timestamp.Date == today))
            return BaseResponse<bool>.ErrorResult("Không thể xóa nhân viên khi đã có lịch trình cho hôm nay!");
        employeeRepository.Delete(employee);
        await _unitOfWork.SaveChangesAsync();
        return BaseResponse<bool>.SuccessResult(true, "Xóa nhân viên thành công");
    }

    public async Task<BaseResponse<EmployeeAccessResponse>> CheckEmployeeAccessAsync(Guid employeeId, Guid gateId,
        SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums.AccessType accessType)
    {
        try
        {
            // Get employee with their face data
            var employeeRepository = _unitOfWork.GetRepositoryByEntity<Employee>();
            var employee = await employeeRepository.GetQueryable()
                .Include(e => e.EmployeeFaces.Where(ef => ef.Status == FaceStatus.Active))
                .Include(e => e.EmployeeSchedules.Where(es => es.IsDeleted == false))
                .FirstOrDefaultAsync(e => e.Id == employeeId && !e.IsDeleted);

            if (employee == null)
            {
                return BaseResponse<EmployeeAccessResponse>.ErrorResult(
                    "We cannot recognize the face in our system!");
            }

            // Check if employee status is active
            if (employee.Status != EmployeeStatus.ACTIVE)
            {
                var statusAccessLog =
                    await CreateAccessLog(employeeId, gateId, accessType, false, "Nhân viên không hoạt động");
                return BaseResponse<EmployeeAccessResponse>.ErrorResult("Nhân viên không hoạt động",
                    new List<string> { "Employee status is not active" });
            }

            //// Check if the employee has at least one active face
            //if (employee.EmployeeFaces == null || !employee.EmployeeFaces.Any())
            //{
            //    var faceAccessLog = await CreateAccessLog(employeeId, gateId, accessType, false, "Nhân viên chưa có dữ liệu khuôn mặt");
            //    return BaseResponse<EmployeeAccessResponse>.ErrorResult("Nhân viên chưa có dữ liệu khuôn mặt",
            //        new List<string> { "No face data registered" });
            //}

            // Get gate details
            var gateRepository = _unitOfWork.GetRepositoryByEntity<Gate>();
            var gate = await gateRepository.GetQueryable()
                .Include(g => g.RoomGates.Where(rg => !rg.IsDeleted))
                .ThenInclude(rg => rg.Room)
                .FirstOrDefaultAsync(g => g.Id == gateId && g.Status == GateStatus.ACTIVE && !g.IsDeleted);

            if (gate == null)
            {
                return BaseResponse<EmployeeAccessResponse>.ErrorResult("Cannot find the gate in our system!");
            }

            var roomGate = gate.RoomGates.FirstOrDefault();
            if (roomGate == null || roomGate.Room == null)
            {
                return BaseResponse<EmployeeAccessResponse>.ErrorResult("The gate is not assigned to any room!");
            }

            var room = roomGate.Room;

            var hasPositionPermission = CheckPositionPermission(employee.Position, room.PermissionLevel);
            if (!hasPositionPermission)
            {
                var positionAccessLog = await CreateAccessLog(employeeId, gateId, accessType, false,
                    "You does not have sufficient access rights to this room");
                return BaseResponse<EmployeeAccessResponse>.ErrorResult("Insufficient permissions to access this room",
                    new List<string> { "Insufficient permission level for this room" });
            }

            // Check employee schedule for today
            var today = DateTime.Today;
            var currentTime = DateTime.Now.TimeOfDay;

            var todaySchedule = employee.EmployeeSchedules
                .Where(es => es.Timestamp.Date == today && es.IsDeleted == false)
                .OrderBy(es => es.StartTime)
                .FirstOrDefault();

            var hasScheduleToday = todaySchedule != null;
            bool hasAccessPermission = false;
            string accessDeniedReason = "";

            // Create response model
            var accessResponse = new EmployeeAccessResponse
            {
                EmployeeId = employee.Id,
                EmployeeName = employee.EmployeeName,
                EmployeeEmail = employee.EmployeeEmail,
                Status = employee.Status,
                Position = employee.Position,
                HasScheduleToday = hasScheduleToday
            };

            if (hasScheduleToday)
            {
                accessResponse.ScheduleStartTime = today.Add(todaySchedule.StartTime);
                accessResponse.ScheduleEndTime = today.Add(todaySchedule.EndTime);

                // Check if current time is within the schedule time range with a 30 min buffer before start time
                var bufferStartTime = todaySchedule.StartTime.Add(TimeSpan.FromMinutes(-30));

                if (currentTime >= bufferStartTime &&
                    currentTime <= todaySchedule.EndTime.Add(TimeSpan.FromMinutes(30)))
                {
                    hasAccessPermission = true;
                }
                else
                {
                    accessDeniedReason = "Out of working schedule range";
                }
            }
            else
            {
                accessDeniedReason = "No working schedule today";
            }

            // Create access log
            var accessLog =
                await CreateAccessLog(employeeId, gateId, accessType, hasAccessPermission, accessDeniedReason);

            var accessLogResponse = _mapper.Map<AccessLogResponse>(accessLog);

            // Update response
            accessResponse.HasAccessPermission = hasAccessPermission;
            accessResponse.AccessDeniedReason = accessDeniedReason;
            accessResponse.AccessLogId = accessLog?.Id;
            accessResponse.AccessLog = accessLogResponse;

            if (hasAccessPermission)
            {
                return BaseResponse<EmployeeAccessResponse>.SuccessResult(accessResponse,
                    "You have access permission");
            }
            else
            {
                return BaseResponse<EmployeeAccessResponse>.ErrorResult(accessDeniedReason,
                    new List<string> { accessDeniedReason });
            }
        }
        catch (Exception ex)
        {
            return BaseResponse<EmployeeAccessResponse>.ErrorResult(
                $"Lỗi kiểm tra quyền truy cập: {ex.Message}",
                new List<string> { ex.ToString() });
        }
    }

    private async Task<AccessLog> CreateAccessLog(Guid employeeId, Guid gateId, AccessType accessType,
        bool accessGranted, string reason = "")
    {
        try
        {
            var employeeRepository = _unitOfWork.GetRepositoryByEntity<Employee>();
            var employee = await employeeRepository.GetQueryable()
                .Include(e => e.EmployeeFaces.Where(ef => ef.Status == FaceStatus.Active))
                .FirstOrDefaultAsync(e => e.Id == employeeId);

            if (employee == null || !employee.EmployeeFaces.Any())
            {
                return null;
            }

            // Get the primary/first face to associate with this access log
            var employeeFace = employee.EmployeeFaces.FirstOrDefault();
            if (employeeFace == null)
            {
                return null;
            }

            var accessLogRepository = _unitOfWork.GetRepositoryByEntity<AccessLog>();
            var accessLog = new AccessLog
            {
                Id = Guid.NewGuid(),
                EmployeeID = employeeId,
                GateID = gateId,
                AccessGranted = accessGranted,
                AccessType = accessType,
                Timestamp = DateTime.Now,
                CreatedDate = DateTime.Now
            };

            await accessLogRepository.AddAsync(accessLog);
            await _unitOfWork.SaveChangesAsync();

            return accessLog;
        }
        catch (Exception)
        {
            // Log the error but continue, as access log creation should not block access decision
            return null;
        }
    }

    public async Task<BaseResponse<EmployeeImportResponse>> ImportEmployeesFromExcelAsync(EmployeeImportRequest request)
    {
        var response = new EmployeeImportResponse();

        try
        {
            var companyRepository = _unitOfWork.GetRepositoryByEntity<Company>();
            var company = await companyRepository.GetQueryable()
                .AsSplitQuery()
                .Include(c => c.Employees.Where(e => !e.IsDeleted))
                .Include(c => c.Orders.Where(o => !o.IsDeleted))
                .ThenInclude(o => o.OrderSubscriptions)
                .ThenInclude(os => os.Subscription)
                .Include(c => c.Organization)
                .FirstOrDefaultAsync(c => c.Id == request.CompanyId);

            if (company == null)
            {
                return BaseResponse<EmployeeImportResponse>.ErrorResult("Không tìm thấy công ty!");
            }

            var currentUserId = GetCurrentUserId();
            var isAdmin = await IsUserAdmin();
            var isOwner = company.Organization.UserID == currentUserId;

            var isCompanyManager = false;
            if (!isAdmin && !isOwner)
            {
                isCompanyManager = await _unitOfWork.GetRepositoryByEntity<OrganizationMember>().GetQueryable()
                    .AnyAsync(m => m.OrganizationId == company.OrganizationID
                                   && m.UserId == currentUserId
                                   && m.IsActive
                                   && !m.IsDeleted
                                   && m.MemberRole == OrganizationMemberRole.CompanyManager);

                if (!isCompanyManager)
                {
                    return BaseResponse<EmployeeImportResponse>.ErrorResult(
                        "Bạn không có quyền thêm nhân viên vào công ty này");
                }
            }

            var activeOrder = company.Orders
                .Where(o => o.OrderStatus == OrderStatus.COMPLETED && o.IsDeleted == false)
                .OrderByDescending(o => o.CreatedDate)
                .FirstOrDefault();

            if (activeOrder == null)
            {
                return BaseResponse<EmployeeImportResponse>.ErrorResult("Công ty chưa có gói dịch vụ hoạt động!");
            }

            var subscription = activeOrder.OrderSubscriptions?.FirstOrDefault()?.Subscription;
            if (subscription == null)
            {
                return BaseResponse<EmployeeImportResponse>.ErrorResult("Không tìm thấy thông tin gói dịch vụ!");
            }

            int currentEmployeeCount = company.Employees.Count;
            int maxEmployees = subscription.MaxEmployees;
            int availableSlots = maxEmployees - currentEmployeeCount;

            if (availableSlots <= 0)
            {
                return BaseResponse<EmployeeImportResponse>.ErrorResult(
                    $"Công ty đã đạt giới hạn {maxEmployees} nhân viên của gói hiện tại!");
            }

            using var stream = new MemoryStream();
            await request.ExcelFile.CopyToAsync(stream);
            stream.Position = 0;

            using var workbook = new XLWorkbook(stream);
            var worksheet = workbook.Worksheets.FirstOrDefault();

            if (worksheet == null)
            {
                return BaseResponse<EmployeeImportResponse>.ErrorResult("Không tìm thấy dữ liệu trong file Excel!");
            }

            var rows = worksheet.RowsUsed().Skip(1);
            if (!rows.Any())
            {
                return BaseResponse<EmployeeImportResponse>.ErrorResult("Không có dữ liệu nhân viên trong file Excel!");
            }

            response.TotalRecords = rows.Count();

            var employeeRepository = _unitOfWork.GetRepositoryByEntity<Employee>();
            var employeeFaceRepository = _unitOfWork.GetRepositoryByEntity<EmployeeFace>();

            var validator = _validator;

            var existingEmployeeEmails = await employeeRepository.GetQueryable()
                .Where(e => !e.IsDeleted)
                .Select(e => e.EmployeeEmail.ToLower())
                .ToListAsync();

            //var customerEmails = await _unitOfWork.GetRepositoryByEntity<ApplicationUser>()
            //    .GetQueryable()
            //    .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            //    .Where(u => u.UserRoles.Any(ur => ur.Role.RoleName.ToLower() == "customer"))
            //    .Select(u => u.Email.ToLower())
            //    .ToListAsync();

            int processedCount = 0;
            DateTime currentUtcTime = DateTime.Now;

            using var httpClient = new HttpClient();
            httpClient.Timeout = TimeSpan.FromSeconds(30);

            foreach (var row in rows)
            {
                if (processedCount >= availableSlots)
                {
                    foreach (var remainingRow in rows.Skip(processedCount))
                    {
                        string name = remainingRow.Cell(1).GetString();
                        string email = remainingRow.Cell(2).GetString();
                        string phone = string.Empty;
                        string position = string.Empty;

                        try
                        {
                            phone = remainingRow.Cell(3).GetString();
                            position = remainingRow.Cell(4).GetString();
                        }
                        catch
                        {
                        }

                        response.Results.Add(new EmployeeImportResult
                        {
                            EmployeeName = name,
                            EmployeeEmail = email,
                            PhoneNumber = phone,
                            Position = !string.IsNullOrEmpty(position)
                                ? (EmployeePosition?)Enum.Parse<EmployeePosition>(position, true)
                                : null,
                            CompanyId = request.CompanyId,
                            Success = false,
                            ErrorMessage = "Vượt quá giới hạn số lượng nhân viên của gói dịch vụ"
                        });
                        response.FailureCount++;
                    }

                    break;
                }

                try
                {
                    string name = row.Cell(1).GetString();
                    string email = row.Cell(2).GetString();
                    string phone = row.Cell(3).GetString();
                    string position = row.Cell(4).GetString();

                    if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(email))
                    {
                        response.Results.Add(new EmployeeImportResult
                        {
                            EmployeeName = name,
                            EmployeeEmail = email,
                            PhoneNumber = phone,
                            Position = !string.IsNullOrEmpty(position)
                                ? (EmployeePosition?)Enum.Parse<EmployeePosition>(position, true)
                                : null,
                            CompanyId = request.CompanyId,
                            Success = false,
                            ErrorMessage = "Tên hoặc email không được để trống"
                        });
                        response.FailureCount++;
                        processedCount++;
                        continue;
                    }

                    //if (customerEmails.Contains(email.ToLower()))
                    //{
                    //    response.Results.Add(new EmployeeImportResult
                    //    {
                    //        EmployeeName = name,
                    //        EmployeeEmail = email,
                    //        PhoneNumber = phone,
                    //        Position = !string.IsNullOrEmpty(position)
                    //            ? (EmployeePosition?)Enum.Parse<EmployeePosition>(position, true)
                    //            : null,
                    //        CompanyId = request.CompanyId,
                    //        Success = false,
                    //        ErrorMessage = "Email đã tồn tại cho một tài khoản khách hàng"
                    //    });
                    //    response.FailureCount++;
                    //    processedCount++;
                    //    continue;
                    //}

                    if (existingEmployeeEmails.Contains(email.ToLower()))
                    {
                        response.Results.Add(new EmployeeImportResult
                        {
                            EmployeeName = name,
                            EmployeeEmail = email,
                            PhoneNumber = phone,
                            Position = !string.IsNullOrEmpty(position)
                                ? (EmployeePosition?)Enum.Parse<EmployeePosition>(position, true)
                                : null,
                            CompanyId = request.CompanyId,
                            Success = false,
                            ErrorMessage = "Email đã tồn tại trong hệ thống"
                        });
                        response.FailureCount++;
                        processedCount++;
                        continue;
                    }

                    if (response.Results.Any(r =>
                            r.Success && r.EmployeeEmail.Equals(email, StringComparison.OrdinalIgnoreCase)))
                    {
                        response.Results.Add(new EmployeeImportResult
                        {
                            EmployeeName = name,
                            EmployeeEmail = email,
                            PhoneNumber = phone,
                            Position = !string.IsNullOrEmpty(position)
                                ? (EmployeePosition?)Enum.Parse<EmployeePosition>(position, true)
                                : null,
                            CompanyId = request.CompanyId,
                            Success = false,
                            ErrorMessage = "Email trùng lặp trong file Excel"
                        });
                        response.FailureCount++;
                        processedCount++;
                        continue;
                    }

                    var employeeRequest = new EmployeeCreateOrUpdateRequest
                    {
                        CompanyId = request.CompanyId,
                        EmployeeName = name,
                        EmployeeEmail = email,
                        PhoneNumber = phone,
                        Status = EmployeeStatus.ACTIVE,
                        Position = Enum.Parse<EmployeePosition>(position, true)
                    };

                    var validationResult = await validator.ValidateAsync(employeeRequest);
                    if (!validationResult.IsValid)
                    {
                        var errorMessages = string.Join(", ", validationResult.Errors.Select(e => e.ErrorMessage));
                        response.Results.Add(new EmployeeImportResult
                        {
                            EmployeeName = name,
                            EmployeeEmail = email,
                            PhoneNumber = phone,
                            Position = !string.IsNullOrEmpty(position)
                                ? (EmployeePosition?)Enum.Parse<EmployeePosition>(position, true)
                                : null,
                            CompanyId = request.CompanyId,
                            Success = false,
                            ErrorMessage = errorMessages
                        });
                        response.FailureCount++;
                        processedCount++;
                        continue;
                    }

                    var employee = _mapper.Map<Employee>(employeeRequest);
                    employee.Id = Guid.NewGuid();
                    employee.IsDeleted = false;
                    employee.CustomerID = currentUserId;
                    employee.EmployeeLoginCode = GenerateEmployeeLoginCode();
                    employee.CreatedDate = currentUtcTime;

                    var employeeFaces = new List<EmployeeFace>();

                    if (!row.Cell(5).IsEmpty())
                    {
                        string faceImageUrl = row.Cell(5).GetString();

                        if (!string.IsNullOrWhiteSpace(faceImageUrl))
                        {
                            try
                            {
                                if (!Uri.TryCreate(faceImageUrl, UriKind.Absolute, out Uri uriResult)
                                    || (uriResult.Scheme != Uri.UriSchemeHttp &&
                                        uriResult.Scheme != Uri.UriSchemeHttps))
                                {
                                    throw new Exception("URL không hợp lệ");
                                }

                                var imageResponse = await httpClient.GetAsync(faceImageUrl);
                                if (!imageResponse.IsSuccessStatusCode)
                                {
                                    throw new Exception(
                                        $"Không thể tải hình ảnh (HTTP {(int)imageResponse.StatusCode})");
                                }

                                var contentType = imageResponse.Content.Headers.ContentType?.MediaType;
                                if (contentType == null || !contentType.StartsWith("image/"))
                                {
                                    throw new Exception("URL không trỏ đến tệp hình ảnh hợp lệ");
                                }

                                using var imageStream = await imageResponse.Content.ReadAsStreamAsync();

                                if (imageStream.Length > 2 * 1024 * 1024)
                                {
                                    throw new Exception("Kích thước ảnh vượt quá 2MB");
                                }

                                using var md5 = MD5.Create();
                                imageStream.Position = 0;
                                var hash = await md5.ComputeHashAsync(imageStream);
                                string imageHash = BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();

                                var employeeFace = new EmployeeFace
                                {
                                    Id = Guid.NewGuid(),
                                    EmployeeID = employee.Id,
                                    FaceImageURL = faceImageUrl,
                                    ImageHash = imageHash,
                                    Quality = FaceQuality.Unknown,
                                    IsTrainedInModel = false,
                                    Status = FaceStatus.WaitingApproval,
                                    ValidFrom = DateTime.Now,
                                    ValidTo = DateTime.Now.AddYears(10),
                                    CreatedDate = currentUtcTime
                                };

                                employeeFaces.Add(employeeFace);
                                await employeeFaceRepository.AddAsync(employeeFace);
                            }
                            catch (Exception ex)
                            {
                                Console.WriteLine($"Face image processing error for {email}: {ex.Message}");
                            }
                        }
                    }

                    await employeeRepository.AddAsync(employee);

                    existingEmployeeEmails.Add(email.ToLower());

                    bool emailSent = false;
                    string emailError = null;

                    try
                    {
                        await _emailService.SendEmployeeLoginCodeAsync(
                            employee.EmployeeEmail,
                            employee.EmployeeName,
                            employee.EmployeeLoginCode
                        );
                        emailSent = true;
                    }
                    catch (Exception ex)
                    {
                        emailError = ex.Message;
                        Console.WriteLine($"Failed to send login email to {email}: {ex.Message}");
                    }

                    response.Results.Add(new EmployeeImportResult
                    {
                        EmployeeName = name,
                        EmployeeEmail = email,
                        Success = true,
                        ErrorMessage = null,
                        Id = employee.Id,
                        CompanyId = employee.CompanyID,
                        PhoneNumber = employee.PhoneNumber,
                        Status = employee.Status,
                        Position = employee.Position,
                    });

                    response.SuccessCount++;
                    processedCount++;
                }
                catch (Exception ex)
                {
                    string name = row.Cell(1).GetString();
                    string email = row.Cell(2).GetString();
                    string phone = string.Empty;
                    string position = string.Empty;

                    try
                    {
                        phone = row.Cell(3).GetString();
                        position = row.Cell(4).GetString();
                    }
                    catch
                    {
                    }

                    response.Results.Add(new EmployeeImportResult
                    {
                        EmployeeName = name,
                        EmployeeEmail = email,
                        PhoneNumber = phone,
                        Position = !string.IsNullOrEmpty(position)
                            ? (EmployeePosition?)Enum.Parse<EmployeePosition>(position, true)
                            : null,
                        CompanyId = request.CompanyId,
                        Success = false,
                        ErrorMessage = $"Lỗi xử lý: {ex.Message}"
                    });
                    response.FailureCount++;
                    processedCount++;
                }
            }

            await _unitOfWork.SaveChangesAsync();
            response.Results = response.Results.OrderBy(r => !r.Success).ThenBy(r => r.EmployeeName).ToList();

            return BaseResponse<EmployeeImportResponse>.SuccessResult(
                response,
                $"Nhập {response.SuccessCount} nhân viên thành công, {response.FailureCount} thất bại"
            );
        }
        catch (Exception ex)
        {
            return BaseResponse<EmployeeImportResponse>.ErrorResult(
                $"Lỗi nhập dữ liệu: {ex.Message}",
                new List<string> { ex.ToString() }
            );
        }
    }

    /// <summary>
    /// Kiểm tra người dùng có phải là Admin không
    /// </summary>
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

    private string GenerateEmployeeLoginCode()
    {
        const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        var random = new Random();
        var code = new StringBuilder("E");

        for (int i = 0; i < 9; i++)
        {
            code.Append(chars[random.Next(chars.Length)]);
        }

        return code.ToString();
    }

    private Guid GetCurrentUserId()
    {
        var uidClaim = _httpContextAccessor.HttpContext?.User.Claims
            .FirstOrDefault(c => c.Type == "uid");

        if (uidClaim == null || !Guid.TryParse(uidClaim.Value, out var userId))
        {
            throw new UnauthorizedAccessException("User not authenticated");
        }

        return userId;
    }

    private bool CheckPositionPermission(EmployeePosition position, PermissionLevel roomPermissionLevel)
    {
        int employeePermissionLevel;
        switch (position)
        {
            case EmployeePosition.DIRECTOR:
                employeePermissionLevel = 3;
                break;
            case EmployeePosition.MANAGER:
                employeePermissionLevel = 2;
                break;
            case EmployeePosition.OFFICER:
            default:
                employeePermissionLevel = 1;
                break;
        }

        return employeePermissionLevel >= (int)roomPermissionLevel;
    }
}