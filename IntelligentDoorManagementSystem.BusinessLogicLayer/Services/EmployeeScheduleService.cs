using System.IO.Compression;
using System.Text;
using AutoMapper;
using BusinessLogicLayer.Helpers;
using BusinessLogicLayer.Models.Requests;
using BusinessLogicLayer.Models.Requests.EmployeeScheduleRequest;
using BusinessLogicLayer.ServiceContracts;
using DataAccessLayer.Entities;
using DataAccessLayer.Enums;
using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using System.Linq.Dynamic.Core;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.EmployeeScheduleResponse;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks.Interfaces;

namespace BusinessLogicLayer.Services;

public class EmployeeScheduleService : IEmployeeScheduleService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<EmployeeScheduleService> _logger;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IMapper _mapper;
    private const double OVERTIME_THRESHOLD = 8.0;
    private readonly IValidator<CreateEmployeeScheduleRequest> _createEmployeeScheduleValidator;
    private readonly IValidator<UpdateEmployeeScheduleRequest> _updateEmployeeScheduleValidator;
    private readonly IDistributedCache _cache;
    private readonly TimeSpan _cacheExpiration = TimeSpan.FromMinutes(15);
    private readonly JsonSerializerSettings _jsonSettings;
    private readonly IEmailService _emailService;

    public EmployeeScheduleService(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ILogger<EmployeeScheduleService> logger,
        IHttpContextAccessor httpContextAccessor,
        IDistributedCache cache,
        IEmailService emailService,
        IValidator<CreateEmployeeScheduleRequest> createEmployeeScheduleValidator,
        IValidator<UpdateEmployeeScheduleRequest> updateEmployeeScheduleValidator)
    {
        _unitOfWork = unitOfWork;
        _createEmployeeScheduleValidator = createEmployeeScheduleValidator;
        _updateEmployeeScheduleValidator = updateEmployeeScheduleValidator;
        _logger = logger;
        _mapper = mapper;
        _emailService = emailService;
        _httpContextAccessor = httpContextAccessor;
        _cache = cache;
        _jsonSettings = new JsonSerializerSettings
        {
            ReferenceLoopHandling = ReferenceLoopHandling.Ignore,
            NullValueHandling = NullValueHandling.Ignore,
            DateTimeZoneHandling = DateTimeZoneHandling.Local
        };
    }

    public async Task<BaseResponse<EmployeeScheduleResponse>> CustomerGetByIdAsync(Guid id, ApprovalStatus? approvalStatus)
    {
        try
        {
            var userId = GetCurrentUserId();
            string cacheKey = $"customer_schedule_{userId}_{id}";

            var response = await GetFromCacheOrDatabase<EmployeeScheduleResponse>(
                cacheKey,
                async () =>
                {
                    var schedule = await _unitOfWork.GetRepositoryByEntity<EmployeeSchedule>()
                        .GetQueryable()
                        .AsSplitQuery()
                        .Include(s => s.Employee)
                            .ThenInclude(e => e.Company)
                            .ThenInclude(c => c.Organization)
                        .Include(s => s.Employee)
                            .ThenInclude(e => e.Company)
                            .ThenInclude(c => c.Location)
                        .FirstOrDefaultAsync(s => s.Id == id && !s.IsDeleted && s.ApprovalStatus == approvalStatus);

                    if (schedule == null)
                    {
                        return null;
                    }

                    // Kiểm tra quyền xem (tổ chức/admin)
                    var isAdmin = await IsUserAdmin();
                    var isOwner = schedule.Employee?.Company?.Organization?.UserID == userId;

                    if (!isAdmin && !isOwner)
                    {
                        // Kiểm tra xem người dùng có phải là LocationManager hoặc CompanyManager không
                        var isMember = await _unitOfWork.GetRepositoryByEntity<OrganizationMember>().GetQueryable()
                            .AnyAsync(m => m.OrganizationId == schedule.Employee.Company.OrganizationID
                                  && m.UserId == userId
                                  && m.IsActive
                                  && !m.IsDeleted);

                        if (!isMember)
                        {
                            return null;
                        }
                    }

                    return _mapper.Map<EmployeeScheduleResponse>(schedule);
                });

            if (response == null)
            {
                var schedule = await _unitOfWork.GetRepositoryByEntity<EmployeeSchedule>()
                    .GetQueryable()
                    .FirstOrDefaultAsync(s => s.Id == id && !s.IsDeleted);

                if (schedule == null)
                {
                    return BaseResponse<EmployeeScheduleResponse>.ErrorResult("Không tìm thấy lịch làm việc");
                }
                else
                {
                    return BaseResponse<EmployeeScheduleResponse>.ErrorResult(
                        "Bạn không có quyền xem lịch làm việc này");
                }
            }

            return BaseResponse<EmployeeScheduleResponse>.SuccessResult(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi lấy lịch làm việc");
            return BaseResponse<EmployeeScheduleResponse>.ErrorResult("Đã xảy ra lỗi khi lấy lịch làm việc");
        }
    }

    public async Task<BaseResponse<EmployeeScheduleResponse>> EmployeeGetByIdAsync(Guid id)
    {
        try
        {
            // Lấy employee ID của người dùng hiện tại
            var currentEmployeeId = await GetCurrentEmployeeIDAsync();
            if (!currentEmployeeId.HasValue)
            {
                return BaseResponse<EmployeeScheduleResponse>.ErrorResult("Không xác định được thông tin nhân viên");
            }

            string cacheKey = $"employee_schedule_{currentEmployeeId.Value}_{id}";

            var response = await GetFromCacheOrDatabase<EmployeeScheduleResponse>(
                cacheKey,
                async () =>
                {
                    var scheduleResult = await _unitOfWork.GetRepositoryByEntity<EmployeeSchedule>()
                        .GetQueryable()
                        .Include(s => s.Employee)
                        .ThenInclude(e => e.Company)
                        .ThenInclude(c => c.Location)
                        .FirstOrDefaultAsync(s => s.Id == id && !s.IsDeleted && s.ApprovalStatus == ApprovalStatus.NONE);

                    if (scheduleResult == null)
                    {
                        return null;
                    }

                    bool hasAccess = scheduleResult.EmployeeID == currentEmployeeId.Value;
                    if (!hasAccess)
                    {
                        _logger.LogWarning(
                            "Employee with ID {EmployeeId} attempted to access schedule {ScheduleId} that doesn't belong to them",
                            currentEmployeeId.Value, id);
                        return null;
                    }

                    return _mapper.Map<EmployeeScheduleResponse>(scheduleResult);
                });

            if (response == null)
            {
                var schedule = await _unitOfWork.GetRepositoryByEntity<EmployeeSchedule>()
                    .GetQueryable()
                    .FirstOrDefaultAsync(s => s.Id == id && !s.IsDeleted && s.ApprovalStatus == ApprovalStatus.NONE);

                if (schedule == null)
                {
                    return BaseResponse<EmployeeScheduleResponse>.ErrorResult("Không tìm thấy lịch làm việc");
                }
                else
                {
                    return BaseResponse<EmployeeScheduleResponse>.ErrorResult(
                        "Bạn không có quyền xem lịch làm việc này");
                }
            }

            return BaseResponse<EmployeeScheduleResponse>.SuccessResult(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi lấy lịch làm việc cho nhân viên. Schedule ID: {ScheduleId}", id);
            return BaseResponse<EmployeeScheduleResponse>.ErrorResult("Đã xảy ra lỗi khi lấy lịch làm việc");
        }
    }

    public async Task<BaseResponse<List<EmployeeScheduleResponse>>> GetEmployeeSchedulesAsync(
        DateTime startDate,
        DateTime endDate,
        ApprovalStatus? approvalStatus)
    {
        try
        {
            var employeeId = await GetCurrentEmployeeIDAsync();

            if (!employeeId.HasValue || employeeId.Value == Guid.Empty)
            {
                return BaseResponse<List<EmployeeScheduleResponse>>.ErrorResult("Không tìm thấy thông tin nhân viên");
            }

            startDate = startDate.Date;
            endDate = endDate.Date.AddHours(23).AddMinutes(59).AddSeconds(59);

            var schedules = await _unitOfWork.GetRepositoryByEntity<EmployeeSchedule>()
                .GetQueryable()
                .AsNoTracking()
                .Where(s => s.EmployeeID == employeeId.Value
                            && s.Timestamp >= startDate
                            && s.Timestamp <= endDate
                            && !s.IsDeleted
                            && s.ApprovalStatus == approvalStatus)
                .Select(s => new
                {
                    s.Id,
                    s.EmployeeID,
                    s.LocationID,
                    s.Timestamp,
                    s.StartTime,
                    s.EndTime,
                    s.Title,
                    s.ScheduleType,
                    s.Code,
                    s.StartDate,
                    s.EndDate,
                    s.ApprovalStatus,
                    LocationName = s.Employee.Company.Location.Address,
                    LocationAddress =
                        $"{s.Employee.Company.Location.Address}, {(s.Employee.Company.Location.District != null ? s.Employee.Company.Location.District + ", " : "")}{s.Employee.Company.Location.City}"
                })
                .OrderBy(s => s.Timestamp)
                .ThenBy(s => s.StartTime)
                .ToListAsync();

            _logger.LogInformation("Found {Count} schedules for employee {EmployeeId}",
                schedules.Count, employeeId);

            var responses = schedules.Select(s => new EmployeeScheduleResponse
            {
                ScheduleID = s.Id,
                EmployeeID = s.EmployeeID,
                LocationID = s.LocationID,
                LocationAddress = s.LocationAddress,
                Timestamp = s.Timestamp,
                StartTime = s.StartTime,
                EndTime = s.EndTime,
                Title = s.Title,
                ScheduleType = s.ScheduleType,
                StartDate = s.StartDate,
                EndDate = s.EndDate,
                ApprovalStatus = s.ApprovalStatus
            }).ToList();

            return BaseResponse<List<EmployeeScheduleResponse>>.SuccessResult(responses);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting employee schedules from {StartDate} to {EndDate}", startDate, endDate);
            return BaseResponse<List<EmployeeScheduleResponse>>.ErrorResult("Đã xảy ra lỗi khi lấy lịch làm việc");
        }
    }

    public async Task<BaseResponse<List<EmployeeScheduleResponse>>> CreateBatchAsync(
        List<CreateEmployeeScheduleRequest> requests)
    {
        try
        {
            var currentUserId = GetCurrentUserId();
            var isAdmin = await IsUserAdmin();

            if (requests == null || !requests.Any())
            {
                return BaseResponse<List<EmployeeScheduleResponse>>.ErrorResult(
                    "Danh sách lịch làm việc không được trống");
            }

            // Kiểm tra lấy thông tin nhân viên đầu tiên để xác định tổ chức
            var firstEmployeeId = requests.First().EmployeeID;
            var employee = await _unitOfWork.GetRepositoryByEntity<Employee>().GetQueryable()
                .Include(e => e.Company)
                .ThenInclude(c => c.Organization)
                .FirstOrDefaultAsync(e => e.Id == firstEmployeeId && !e.IsDeleted);

            if (employee == null)
            {
                return BaseResponse<List<EmployeeScheduleResponse>>.ErrorResult("Không tìm thấy thông tin nhân viên");
            }

            var organizationId = employee.Company.OrganizationID;
            var isOwner = employee.Company.Organization.UserID == currentUserId;

            // Kiểm tra quyền tạo lịch làm việc - chỉ Admin, Owner và CompanyManager
            if (!isAdmin && !isOwner)
            {
                // Kiểm tra xem người dùng có phải là CompanyManager không
                var isCompanyManager = await _unitOfWork.GetRepositoryByEntity<OrganizationMember>().GetQueryable()
                    .AnyAsync(m => m.OrganizationId == organizationId
                          && m.UserId == currentUserId
                          && m.IsActive
                          && !m.IsDeleted
                          && m.MemberRole == OrganizationMemberRole.CompanyManager);

                if (!isCompanyManager)
                {
                    return BaseResponse<List<EmployeeScheduleResponse>>.ErrorResult(
                        "Bạn không có quyền tạo lịch làm việc cho nhân viên");
                }
            }

            var schedules = new List<EmployeeSchedule>();

            foreach (var request in requests)
            {
                // Validate request data
                var validationResult = await _createEmployeeScheduleValidator.ValidateAsync(request);
                if (!validationResult.IsValid)
                {
                    var errors = string.Join(", ", validationResult.Errors.Select(e => e.ErrorMessage));
                    _logger.LogWarning("Dữ liệu không hợp lệ: {Errors}", errors);
                    return BaseResponse<List<EmployeeScheduleResponse>>.ErrorResult(errors);
                }

                // Validate ngày cuối tuần
                if (request.Timestamp.DayOfWeek == DayOfWeek.Saturday ||
                    request.Timestamp.DayOfWeek == DayOfWeek.Sunday)
                {
                    _logger.LogWarning(
                        "User {UserId} đang cố gắng tạo lịch vào ngày cuối tuần cho employee {EmployeeId}",
                        currentUserId, request.EmployeeID);
                    return BaseResponse<List<EmployeeScheduleResponse>>.ErrorResult(
                        $"Không thể tạo lịch làm việc vào ngày {request.Timestamp.DayOfWeek}");
                }

                // Get employee với location
                var (employeeInfo, errorMessage) = await GetEmployeeWithLocation(request.EmployeeID);
                if (employeeInfo == null)
                {
                    return BaseResponse<List<EmployeeScheduleResponse>>.ErrorResult(errorMessage);
                }

                // Validate employee thuộc về organization của user
                var employeeValidation = await ValidateEmployeeOwnership(request.EmployeeID, currentUserId, isAdmin, isOwner);
                if (!employeeValidation.Success)
                {
                    return BaseResponse<List<EmployeeScheduleResponse>>.ErrorResult(employeeValidation.Message);
                }

                // Validate employee chưa có lịch trong ngày này
                var dailyScheduleValidation = await ValidateEmployeeDailySchedule(
                    request.EmployeeID,
                    request.Timestamp);
                if (!dailyScheduleValidation.Success)
                {
                    return BaseResponse<List<EmployeeScheduleResponse>>.ErrorResult(dailyScheduleValidation.Message);
                }

                // Validate loại lịch và số giờ làm việc
                var scheduleTypeValidation = await ValidateScheduleTypeAndWorkingHours(
                    request.StartTime,
                    request.EndTime,
                    request.ScheduleType);
                if (!scheduleTypeValidation.Success)
                {
                    return BaseResponse<List<EmployeeScheduleResponse>>.ErrorResult(scheduleTypeValidation.Message);
                }

                var schedule = new EmployeeSchedule
                {
                    EmployeeID = request.EmployeeID,
                    LocationID = employeeInfo.Company.Location.Id,
                    Timestamp = request.Timestamp,
                    Title = request.Title,
                    StartTime = request.StartTime,
                    EndTime = request.EndTime,
                    ScheduleType = request.ScheduleType,
                    Code = GenerateCode(typeof(EmployeeSchedule).Name.ToUpper()),
                    CreatedDate = GetLocalTime(),
                    StartDate = request.StartDate,
                    EndDate = request.EndDate,
                    ApprovalStatus = ApprovalStatus.NONE
                };

                schedules.Add(schedule);
            }

            // Lưu tất cả schedules
            await _unitOfWork.GetRepositoryByEntity<EmployeeSchedule>().AddRangeAsync(schedules);
            var result = await _unitOfWork.SaveChangesAsync();

            if (!result)
            {
                return BaseResponse<List<EmployeeScheduleResponse>>.ErrorResult("Lỗi khi lưu lịch trình");
            }

            foreach (var schedule in schedules)
            {
                await InvalidateEmployeeScheduleCache(schedule.EmployeeID);
            }

            var responses = _mapper.Map<List<EmployeeScheduleResponse>>(schedules);
            return BaseResponse<List<EmployeeScheduleResponse>>.SuccessResult(
                null,
                "Tạo mới lịch làm việc nhân viên thành công"
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi tạo lịch trình hàng loạt");
            return BaseResponse<List<EmployeeScheduleResponse>>.ErrorResult("Lỗi khi tạo lịch trình hàng loạt");
        }
    }

    public async Task<BaseResponse<EmployeeScheduleResponse>> UpdateAsync(
        Guid scheduleId,
        UpdateEmployeeScheduleRequest request)
    {
        try
        {
            var currentUserId = GetCurrentUserId();
            var isAdmin = await IsUserAdmin();

            if (request == null)
                throw new ArgumentNullException(nameof(request));

            // 1. Validate request data
            var validationResult = await _updateEmployeeScheduleValidator.ValidateAsync(request);
            if (!validationResult.IsValid)
            {
                string errors = string.Join(", ", validationResult.Errors.Select(e => e.ErrorMessage));
                _logger.LogWarning("Dữ liệu không hợp lệ: {Errors}", errors);
                return BaseResponse<EmployeeScheduleResponse>.ErrorResult(errors);
            }

            // 2. Get existing schedule
            var existingSchedule = await _unitOfWork.GetRepositoryByEntity<EmployeeSchedule>()
                .GetQueryable()
                .AsSplitQuery()
                .Include(s => s.Employee)
                    .ThenInclude(e => e.Company)
                    .ThenInclude(c => c.Location)
                .Include(s => s.Employee)
                    .ThenInclude(e => e.Company)
                    .ThenInclude(c => c.Organization)
                .FirstOrDefaultAsync(s => s.Id == scheduleId && !s.IsDeleted);

            if (existingSchedule == null)
            {
                return BaseResponse<EmployeeScheduleResponse>.ErrorResult("Không tìm thấy lịch làm việc");
            }

            // Kiểm tra quyền cập nhật lịch làm việc - chỉ Admin, Owner và CompanyManager
            var organizationId = existingSchedule.Employee.Company.OrganizationID;
            var isOwner = existingSchedule.Employee.Company.Organization.UserID == currentUserId;

            if (!isAdmin && !isOwner)
            {
                // Kiểm tra xem người dùng có phải là CompanyManager không
                var isCompanyManager = await _unitOfWork.GetRepositoryByEntity<OrganizationMember>().GetQueryable()
                    .AnyAsync(m => m.OrganizationId == organizationId
                          && m.UserId == currentUserId
                          && m.IsActive
                          && !m.IsDeleted
                          && m.MemberRole == OrganizationMemberRole.CompanyManager);

                if (!isCompanyManager)
                {
                    return BaseResponse<EmployeeScheduleResponse>.ErrorResult(
                        "Bạn không có quyền cập nhật lịch làm việc này");
                }
            }

            // 3. Validate working time
            var workingTimeValidation = await ValidateWorkingTime(scheduleId);
            if (!workingTimeValidation.Success)
            {
                return BaseResponse<EmployeeScheduleResponse>.ErrorResult(workingTimeValidation.Message);
            }

            // 4. Validate weekend
            if (request.Timestamp.DayOfWeek == DayOfWeek.Saturday ||
                request.Timestamp.DayOfWeek == DayOfWeek.Sunday)
            {
                _logger.LogWarning(
                    "User {UserId} đang cố gắng cập nhật lịch vào ngày cuối tuần",
                    currentUserId);
                return BaseResponse<EmployeeScheduleResponse>.ErrorResult(
                    $"Không thể cập nhật lịch làm việc vào ngày {request.Timestamp.DayOfWeek}");
            }

            // 5. Validate employee
            var employeeValidation = await ValidateEmployeeOwnership(existingSchedule.EmployeeID, currentUserId, isAdmin, isOwner);
            if (!employeeValidation.Success)
            {
                return BaseResponse<EmployeeScheduleResponse>.ErrorResult(employeeValidation.Message);
            }

            // 6. Validate daily schedule
            if (existingSchedule.Timestamp.Date != request.Timestamp.Date)
            {
                var dailyScheduleValidation = await ValidateEmployeeDailySchedule(
                    existingSchedule.EmployeeID,
                    request.Timestamp,
                    scheduleId);
                if (!dailyScheduleValidation.Success)
                {
                    return BaseResponse<EmployeeScheduleResponse>.ErrorResult(dailyScheduleValidation.Message);
                }
            }

            // 7. Validate schedule type and working hours
            var scheduleTypeValidation = await ValidateScheduleTypeAndWorkingHours(
                request.StartTime,
                request.EndTime,
                request.ScheduleType);
            if (!scheduleTypeValidation.Success)
            {
                return BaseResponse<EmployeeScheduleResponse>.ErrorResult(scheduleTypeValidation.Message);
            }

            // Update existing schedule
            existingSchedule.Timestamp = request.Timestamp;
            existingSchedule.Title = request.Title;
            existingSchedule.StartTime = request.StartTime;
            existingSchedule.EndTime = request.EndTime;
            existingSchedule.ScheduleType = request.ScheduleType;
            existingSchedule.LastUpdatedDate = GetLocalTime();
            existingSchedule.StartDate = request.StartDate;
            existingSchedule.EndDate = request.EndDate;

            await _unitOfWork.GetRepositoryByEntity<EmployeeSchedule>().UpdateAsync(existingSchedule);
            var result = await _unitOfWork.SaveChangesAsync();

            if (!result)
            {
                return BaseResponse<EmployeeScheduleResponse>.ErrorResult("Lỗi khi cập nhật lịch làm việc");
            }

            if (result)
            {
                await InvalidateEmployeeScheduleCache(existingSchedule.EmployeeID);
            }

            var response = _mapper.Map<EmployeeScheduleResponse>(existingSchedule);
            return BaseResponse<EmployeeScheduleResponse>.SuccessResult(
                null,
                "Cập nhật lịch làm việc của nhân viên thành công"
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi cập nhật lịch làm việc: {Message}", ex.Message);
            return BaseResponse<EmployeeScheduleResponse>.ErrorResult("Đã xảy ra lỗi khi cập nhật lịch làm việc");
        }
    }

    public async Task<BaseResponse<bool>> DeleteAsync(Guid scheduleId)
    {
        try
        {
            var currentUserId = GetCurrentUserId();
            var isAdmin = await IsUserAdmin();

            var schedule = await _unitOfWork.GetRepositoryByEntity<EmployeeSchedule>()
                .GetQueryable()
                .Include(s => s.Employee)
                .ThenInclude(e => e.Company)
                .ThenInclude(c => c.Organization)
                .FirstOrDefaultAsync(s => s.Id == scheduleId && !s.IsDeleted);

            if (schedule == null)
            {
                return BaseResponse<bool>.ErrorResult("Không tìm thấy lịch làm việc");
            }

            // Kiểm tra quyền xóa lịch làm việc - chỉ Admin, Owner và CompanyManager
            var organizationId = schedule.Employee.Company.OrganizationID;
            var isOwner = schedule.Employee.Company.Organization.UserID == currentUserId;

            if (!isAdmin && !isOwner)
            {
                // Kiểm tra xem người dùng có phải là CompanyManager không
                var isCompanyManager = await _unitOfWork.GetRepositoryByEntity<OrganizationMember>().GetQueryable()
                    .AnyAsync(m => m.OrganizationId == organizationId
                          && m.UserId == currentUserId
                          && m.IsActive
                          && !m.IsDeleted
                          && m.MemberRole == OrganizationMemberRole.CompanyManager);

                if (!isCompanyManager)
                {
                    return BaseResponse<bool>.ErrorResult("Bạn không có quyền xóa lịch làm việc này");
                }
            }

            // Validate employee thuộc về organization của user
            var employeeValidation = await ValidateEmployeeOwnership(schedule.EmployeeID, currentUserId, isAdmin, isOwner);
            if (!employeeValidation.Success)
            {
                return BaseResponse<bool>.ErrorResult(employeeValidation.Message);
            }

            // Validate không thể xóa lịch làm việc khi đang trong giờ làm
            var workingTimeValidation = await ValidateWorkingTime(scheduleId);
            if (!workingTimeValidation.Success)
            {
                return BaseResponse<bool>.ErrorResult(workingTimeValidation.Message);
            }

            var deleted = await _unitOfWork.GetRepositoryByEntity<EmployeeSchedule>().DeleteAsync(scheduleId);
            if (!deleted)
            {
                return BaseResponse<bool>.ErrorResult("Lỗi khi xóa lịch làm việc");
            }

            if (deleted)
            {
                await InvalidateEmployeeScheduleCache(schedule.EmployeeID);
            }

            return BaseResponse<bool>.SuccessResult(true, "Xóa lịch làm việc thành công");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi xóa lịch làm việc");
            return BaseResponse<bool>.ErrorResult("Đã xảy ra lỗi khi xóa lịch làm việc");
        }
    }

    public async Task<BaseResponse<EmployeeScheduleResponse>> CreateOvertimeRequestAsync(
    CreateOvertimeRequest dto)
    {
        try
        {
            // Kiểm tra ngày yêu cầu có phải là hôm nay không
            if (dto.Date.Date != DateTime.Today)
            {
                return BaseResponse<EmployeeScheduleResponse>.ErrorResult(
                    "Chỉ được phép đăng ký làm thêm giờ cho ngày hôm nay.");
            }

            var employee = await _unitOfWork.GetRepositoryByEntity<Employee>()
                .GetQueryable()
                .Include(e => e.Company)
                    .ThenInclude(c => c.Organization)
                .Include(e => e.Company)
                    .ThenInclude(c => c.Location)
                .FirstOrDefaultAsync(e => e.Id == dto.EmployeeId && !e.IsDeleted);

            if (employee == null)
            {
                return BaseResponse<EmployeeScheduleResponse>.ErrorResult(
                    "Không tìm thấy nhân viên trong hệ thống.");
            }

            var repo = _unitOfWork.GetRepositoryByEntity<EmployeeSchedule>();

            // Kiểm tra xem đã có yêu cầu OT nào chờ duyệt hoặc đã phê duyệt cho ngày này chưa
            var existingOTRequest = await repo.GetQueryable()
                .FirstOrDefaultAsync(s =>
                    s.EmployeeID == dto.EmployeeId &&
                    !s.IsDeleted &&
                    s.ScheduleType == ScheduleType.OVERTIME &&
                    (s.ApprovalStatus == ApprovalStatus.PENDING || s.ApprovalStatus == ApprovalStatus.APPROVED) &&
                    s.Timestamp.Date == dto.Date.Date);

            if (existingOTRequest != null)
            {
                string statusMessage = existingOTRequest.ApprovalStatus == ApprovalStatus.PENDING
                    ? "đang chờ duyệt"
                    : "đã được duyệt";

                return BaseResponse<EmployeeScheduleResponse>.ErrorResult(
                    $"Bạn đã có yêu cầu làm thêm giờ {statusMessage} cho ngày này.");
            }

            // Tìm lịch làm việc thường trong ngày
            var regular = await repo.GetQueryable()
                .FirstOrDefaultAsync(s =>
                    s.EmployeeID == dto.EmployeeId &&
                    !s.IsDeleted &&
                    s.ScheduleType == ScheduleType.REGULAR &&
                    s.ApprovalStatus == ApprovalStatus.NONE &&
                    s.Timestamp.Date == dto.Date.Date);

            if (regular == null)
            {
                return BaseResponse<EmployeeScheduleResponse>.ErrorResult(
                    "Không tìm thấy lịch làm việc thường cho ngày này.");
            }

            var overtimeStart = regular.EndTime;
            var overtimeEnd = overtimeStart.Add(dto.Duration);

            var otSchedule = new EmployeeSchedule
            {
                EmployeeID = dto.EmployeeId,
                LocationID = employee.Company.Location.Id,
                Timestamp = dto.Date.Date,
                StartTime = overtimeStart,
                EndTime = overtimeEnd,
                ScheduleType = ScheduleType.OVERTIME,
                ApprovalStatus = ApprovalStatus.PENDING,
                Title = $"OT Request: {dto.Reason}",
                CreatedDate = GetLocalTime(),
                Code = GenerateCode("OVERTIME")
            };

            await repo.AddAsync(otSchedule);
            await _unitOfWork.SaveChangesAsync();

            var response = _mapper.Map<EmployeeScheduleResponse>(otSchedule);

            // Phần code gửi thông báo và email giữ nguyên
            var orgId = employee.Company.OrganizationID;

            var owner = await _unitOfWork.GetRepositoryByEntity<Organization>()
                .GetQueryable()
                .Include(o => o.ApplicationUser)
                .Where(o => o.Id == orgId)
                .Select(o => o.ApplicationUser)
                .FirstOrDefaultAsync();

            var orgMembers = await _unitOfWork.GetRepositoryByEntity<OrganizationMember>()
                .GetQueryable()
                .Include(m => m.User)
                .Where(m =>
                    m.OrganizationId == orgId &&
                    m.IsActive &&
                    !m.IsDeleted)
                .ToListAsync();

            var recipients = new List<ApplicationUser>();
            if (owner != null) recipients.Add(owner);
            recipients.AddRange(orgMembers.Select(m => m.User));
            var distinctRecipients = recipients
                .GroupBy(u => u.Id)
                .Select(g => g.First())
                .ToList();

            foreach (var user in distinctRecipients)
            {
                var notif = new Notification
                {
                    UserId = user.Id,
                    NotificationType = NotificationType.General,
                    Title = "Có yêu cầu OT mới",
                    
                    Message = $"{employee.EmployeeName} vừa gửi yêu cầu OT ngày {otSchedule.Timestamp:dd/MM/yyyy} " +
                                       $"từ {otSchedule.StartTime:hh\\:mm\\:ss} đến {otSchedule.EndTime:hh\\:mm\\:ss}.",
                    CreatedDate = DateTime.Now,
                    IsRead = false,
                    EndDate = DateTime.Now.AddDays(7)
                };
                await _unitOfWork.GetRepositoryByEntity<Notification>().AddAsync(notif);

                _ = _emailService.SendOvertimeNotificationAsync(
                    toEmail: user.Email,
                    userName: user.PersonName,
                    employeeName: employee.EmployeeName,
                    date: otSchedule.Timestamp,
                    startTime: otSchedule.StartTime,
                    endTime: otSchedule.EndTime,
                    reason: dto.Reason
                );
            }

            await _unitOfWork.SaveChangesAsync();

            return BaseResponse<EmployeeScheduleResponse>.SuccessResult(
                response,
                "Đã gửi yêu cầu làm thêm giờ thành công.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi tạo yêu cầu OT cho Employee {EmployeeId}", dto.EmployeeId);
            return BaseResponse<EmployeeScheduleResponse>.ErrorResult(
                "Đã có lỗi xảy ra khi gửi yêu cầu làm thêm giờ.");
        }
    }

    public async Task<BaseResponse<bool>> ApproveOrRejectOvertimeAsync(
        Guid scheduleId,
        bool isApproved,
        string? reason = null)
    {
        try
        {
            var schedule = await _unitOfWork.GetRepositoryByEntity<EmployeeSchedule>()
                .GetQueryable()
                .Include(s => s.Employee)
                    .ThenInclude(e => e.Company)
                    .ThenInclude(c => c.Organization)
                .Include(s => s.Employee)
                    .ThenInclude(e => e.Company)
                    .ThenInclude(c => c.Location)
                .AsSplitQuery()
                .FirstOrDefaultAsync(s =>
                    s.Id == scheduleId &&
                    !s.IsDeleted &&
                    s.ScheduleType == ScheduleType.OVERTIME &&
                    s.ApprovalStatus == ApprovalStatus.PENDING);

            if (schedule == null)
            {
                return BaseResponse<bool>.ErrorResult(
                    "Không tìm thấy yêu cầu OT phù hợp hoặc yêu cầu không ở trạng thái chờ duyệt");
            }

            schedule.ApprovalStatus = isApproved
                ? ApprovalStatus.APPROVED
                : ApprovalStatus.REJECTED;
            schedule.LastUpdatedDate = GetLocalTime();

            if (isApproved)
            {
                var date = schedule.Timestamp.Date;
                var repo = _unitOfWork.GetRepositoryByEntity<EmployeeSchedule>();
                var regular = await repo.GetQueryable()
                    .FirstOrDefaultAsync(s =>
                        s.EmployeeID == schedule.EmployeeID &&
                        !s.IsDeleted &&
                        s.ScheduleType == ScheduleType.REGULAR &&
                        s.ApprovalStatus == ApprovalStatus.NONE &&
                        s.Timestamp.Date == date);

                if (regular != null)
                {
                    var duration = schedule.EndTime - schedule.StartTime;

                    regular.EndTime = regular.EndTime.Add(duration);

                    regular.ScheduleType = ScheduleType.OVERTIME;
                    regular.Title = $"Overtime: {regular.Title}";
                    regular.LastUpdatedDate = GetLocalTime();

                    await repo.UpdateAsync(regular);
                }
                else
                {
                    _logger.LogWarning(
                        "Không tìm thấy lịch REGULAR để điều chỉnh OT cho Employee {EmployeeId} ngày {Date}",
                        schedule.EmployeeID, date);
                }
            }

            await _unitOfWork.GetRepositoryByEntity<EmployeeSchedule>()
                .UpdateAsync(schedule);

            var saved = await _unitOfWork.SaveChangesAsync();
            if (!saved)
            {
                return BaseResponse<bool>.ErrorResult("Không thể cập nhật trạng thái OT");
            }

            var emp = schedule.Employee;
            var employeeEmail = emp.EmployeeEmail;
            var employeeName = emp.EmployeeName;
            var orgName = emp.Company.Organization.OrganizationName;
            var companyName = emp.Company.CompanyName;
            var otDate = schedule.Timestamp.ToString("dd/MM/yyyy");
            var timeRange = $"{schedule.StartTime:hh\\:mm\\:ss} - {schedule.EndTime:hh\\:mm\\:ss}";
            var location = schedule.Employee.Company.Location?.Address ?? string.Empty;

            _ = _emailService.SendOvertimeApprovalResultEmailAsync(
                to: employeeEmail,
                fullName: employeeName,
                orgName: orgName,
                companyName: companyName,
                date: otDate,
                timeRange: timeRange,
                location: location,
                isApproved: isApproved,
                reason: reason
            );

            // 6. Xóa cache nếu có
            await InvalidateEmployeeScheduleCache(schedule.EmployeeID);

            return BaseResponse<bool>.SuccessResult(
                true,
                isApproved
                    ? "Đã phê duyệt OT và cập nhật lịch làm việc"
                    : "Đã từ chối yêu cầu OT");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi xử lý OT cho lịch {ScheduleId}", scheduleId);
            return BaseResponse<bool>.ErrorResult("Lỗi khi xử lý yêu cầu OT");
        }
    }

    public async Task<BaseListResponse<EmployeeScheduleResponse>> GetEmployeeSchedulesWithPagingAsync(
        ApprovalStatus? approvalStatus,
        int pageNumber,
        int pageSize,
        string sortBy,
        string sortDirection,
        Guid companyId)
    {
        try
        {
            var currentUserId = GetCurrentUserId();
            var isAdmin = await IsUserAdmin();

            // Create query với logic cho CUSTOMER và thành viên tổ chức
            var query = _unitOfWork.GetRepositoryByEntity<EmployeeSchedule>()
                .GetQueryable()
                .AsNoTracking()
                .Include(s => s.Employee)
                    .ThenInclude(e => e.Company)
                    .ThenInclude(c => c.Organization)
                .Include(s => s.Employee)
                    .ThenInclude(e => e.Company)
                    .ThenInclude(c => c.Location)
                .Where(s => !s.IsDeleted);

            if (!isAdmin)
            {
                var ownedOrganizationIds = await _unitOfWork.GetRepositoryByEntity<Organization>()
                    .GetQueryable()
                    .Where(o => o.UserID == currentUserId && !o.IsDeleted)
                    .Select(o => o.Id)
                    .ToListAsync();

                var memberOrganizationIds = await _unitOfWork.GetRepositoryByEntity<OrganizationMember>()
                    .GetQueryable()
                    .Where(m => m.UserId == currentUserId && m.IsActive && !m.IsDeleted)
                    .Select(m => m.OrganizationId)
                    .ToListAsync();

                var allOrganizationIds = ownedOrganizationIds.Union(memberOrganizationIds).ToList();

                if (!allOrganizationIds.Any())
                {
                    return BaseListResponse<EmployeeScheduleResponse>.ErrorResult(
                        "Bạn không có quyền xem lịch làm việc của nhân viên");
                }

                var companyIds = await _unitOfWork.GetRepositoryByEntity<Company>()
                    .GetQueryable()
                    .Where(c => allOrganizationIds.Contains(c.OrganizationID) && !c.IsDeleted)
                    .Select(c => c.Id)
                    .ToListAsync();

                query = query.Where(s => s.Employee.CompanyID != Guid.Empty && companyIds.Contains(s.Employee.CompanyID));
            }

            // Apply approval status filter
            if (approvalStatus.HasValue)
            {
                query = query.Where(s => s.ApprovalStatus == approvalStatus.Value);
            }
            else
            {
                // By default, exclude schedules with approval status NONE if not specified
                query = query.Where(s => s.ApprovalStatus != ApprovalStatus.NONE);
            }

            // Include related entities
            query = query
                .Include(s => s.Employee)
                .ThenInclude(e => e.Company)
                .ThenInclude(c => c.Location)
                .Where(s => s.Employee.Company.Id == companyId);

            // Count total records (for pagination metadata)
            var totalCount = await query.CountAsync();

            // Apply sorting
            if (!string.IsNullOrWhiteSpace(sortBy))
            {
                // Validate sort property exists on the model to prevent errors
                // Convert first letter to uppercase to match C# property names
                var validSortProperties = new[] {
                "Timestamp", "StartTime", "EndTime", "Title",
                "ScheduleType", "ApprovalStatus", "StartDate", "EndDate"
            };

                var normalizedSortBy = char.ToUpper(sortBy[0]) + sortBy.Substring(1);

                if (validSortProperties.Contains(normalizedSortBy))
                {
                    sortBy = normalizedSortBy;
                }
                else
                {
                    // Default to Timestamp if invalid sort property
                    sortBy = "Timestamp";
                }

                // Validate and normalize sort direction
                sortDirection = sortDirection?.ToLower() == "desc" ? "desc" : "asc";

                // Apply sorting using Dynamic LINQ
                query = query.OrderBy($"{sortBy} {sortDirection}");
            }
            else
            {
                // Default sort
                query = query.OrderBy(s => s.Timestamp);
            }

            // Apply pagination
            var pagedData = await query
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .Select(s => new
                {
                    s.Id,
                    s.EmployeeID,
                    s.LocationID,
                    s.Timestamp,
                    s.StartTime,
                    s.EndTime,
                    s.Title,
                    s.ScheduleType,
                    s.StartDate,
                    s.EndDate,
                    s.ApprovalStatus,
                    LocationAddress = $"{s.Employee.Company.Location.Address}, {(s.Employee.Company.Location.District != null ? s.Employee.Company.Location.District + ", " : "")}{s.Employee.Company.Location.City}"
                })
                .ToListAsync();

            // Map to response DTOs
            var responses = pagedData.Select(s => new EmployeeScheduleResponse
            {
                ScheduleID = s.Id,
                EmployeeID = s.EmployeeID,
                LocationID = s.LocationID,
                LocationAddress = s.LocationAddress,
                Timestamp = s.Timestamp,
                StartTime = s.StartTime,
                EndTime = s.EndTime,
                Title = s.Title,
                ScheduleType = s.ScheduleType,
                StartDate = s.StartDate,
                EndDate = s.EndDate,
                ApprovalStatus = s.ApprovalStatus
            }).ToList();

            _logger.LogInformation("Found {Count} schedules for CUSTOMER user {UserId} (Page {PageNumber}, PageSize {PageSize})",
                responses.Count, currentUserId, pageNumber, pageSize);

            return BaseListResponse<EmployeeScheduleResponse>.SuccessResult(
                responses,
                totalCount,
                pageSize,
                pageNumber,
                "Lấy danh sách lịch làm việc thành công"
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting employee schedules with paging for CUSTOMER");
            return BaseListResponse<EmployeeScheduleResponse>.ErrorResult("Đã xảy ra lỗi khi lấy lịch làm việc");
        }
    }
    #region Helper Method

    private async Task<bool> ValidateCustomerAccess(Guid userId)
    {
        var userRole = await _unitOfWork.GetRepositoryByEntity<UserRole>().GetQueryable()
            .Include(ur => ur.Role)
            .FirstOrDefaultAsync(ur => ur.UserID == userId &&
                                       ur.Role.RoleName == "CUSTOMER");

        return userRole != null;
    }

    private async Task<BaseResponse<bool>> ValidateEmployee(Guid employeeId, Guid userId)
    {
        try
        {
            var userOrganizations = await _unitOfWork.GetRepositoryByEntity<Organization>()
                .GetQueryable()
                .Where(o => o.UserID == userId && !o.IsDeleted)
                .Select(o => o.Id)
                .ToListAsync();

            if (!userOrganizations.Any())
            {
                _logger.LogWarning("Không tìm thấy tổ chức nào của user {UserId}", userId);
                return BaseResponse<bool>.ErrorResult("Không tìm thấy tổ chức của người dùng");
            }

            var companyIds = await _unitOfWork.GetRepositoryByEntity<Company>()
                .GetQueryable()
                .Where(c => userOrganizations.Contains(c.OrganizationID) && !c.IsDeleted)
                .Select(c => c.Id)
                .ToListAsync();

            // Check quyen so huu Company va Organization
            var employee = await _unitOfWork.GetRepositoryByEntity<Employee>()
                .GetQueryable()
                .Include(e => e.Company)
                .FirstOrDefaultAsync(e =>
                    e.Id == employeeId &&
                    companyIds.Contains(e.CompanyID) &&
                    userOrganizations.Contains(e.Company.OrganizationID) &&
                    !e.IsDeleted);

            if (employee == null)
            {
                _logger.LogWarning(
                    "Employee không thuộc về tổ chức của user. EmployeeId: {EmployeeId}, UserId: {UserId}",
                    employeeId,
                    userId);
                return BaseResponse<bool>.ErrorResult("Employee không thuộc về tổ chức của bạn");
            }

            return BaseResponse<bool>.SuccessResult(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi xác thực nhân viên cho người dùng {UserId}", userId);
            throw;
        }
    }

    private async Task<BaseResponse<bool>> ValidateEmployeeDailySchedule(
        Guid employeeId,
        DateTime timestamp,
        Guid? excludeScheduleId = null)
    {
        try
        {
            var query = _unitOfWork.GetRepositoryByEntity<EmployeeSchedule>()
                .GetQueryable()
                .Where(s => s.EmployeeID == employeeId &&
                            s.Timestamp.Date == timestamp.Date);

            if (excludeScheduleId.HasValue)
            {
                query = query.Where(s => s.Id != excludeScheduleId.Value);
            }

            // Chỉ kiểm tra các lịch chưa bị xóa và đang active
            var existingSchedule = await query.FirstOrDefaultAsync(s => !s.IsDeleted);

            if (existingSchedule != null)
            {
                return BaseResponse<bool>.ErrorResult(
                    $"Nhân viên đã được phân công lịch làm việc vào ngày {timestamp:dd/MM/yyyy}");
            }

            return BaseResponse<bool>.SuccessResult(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi xác thực lịch trình cho nhân viên {EmployeeId}", employeeId);
            throw;
        }
    }

    private async Task<BaseResponse<bool>> ValidateScheduleTypeAndWorkingHours(
        TimeSpan startTime,
        TimeSpan endTime,
        ScheduleType scheduleType)
    {
        var workingHours = (endTime - startTime).TotalHours;

        if (workingHours > OVERTIME_THRESHOLD && scheduleType == ScheduleType.REGULAR)
        {
            return BaseResponse<bool>.ErrorResult(
                $"Số giờ làm việc vượt quá {OVERTIME_THRESHOLD} giờ, loại lịch phải là OVERTIME");
        }

        if (workingHours <= 0)
        {
            return BaseResponse<bool>.ErrorResult("Thời gian kết thúc phải sau thời gian bắt đầu");
        }

        return BaseResponse<bool>.SuccessResult(true);
    }

    private async Task<(Employee Employee, string ErrorMessage)> GetEmployeeWithLocation(Guid employeeId)
    {
        var employee = await _unitOfWork.GetRepositoryByEntity<Employee>()
            .GetQueryable()
            .Include(e => e.Company)
            .ThenInclude(c => c.Location)
            .FirstOrDefaultAsync(e => e.Id == employeeId && !e.IsDeleted);

        if (employee == null)
        {
            return (null, "Không tìm thấy nhân viên");
        }

        if (employee.Company?.Location == null)
        {
            return (null, "Nhân viên chưa được gán công ty hoặc công ty chưa có địa điểm");
        }

        return (employee, null);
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

    private bool IsEmployeeWorking(DateTime timestamp, TimeSpan startTime, TimeSpan endTime)
    {
        var currentTime = GetLocalTime();
        var scheduleDate = timestamp.Date;

        // Nếu không phải ngày hôm nay thì không cần check
        if (scheduleDate.Date != currentTime.Date) return false;

        var currentTimeOfDay = currentTime.TimeOfDay;
        return currentTimeOfDay >= startTime && currentTimeOfDay <= endTime;
    }

    private async Task<BaseResponse<bool>> ValidateWorkingTime(Guid scheduleId)
    {
        try
        {
            var schedule = await _unitOfWork.GetRepositoryByEntity<EmployeeSchedule>()
                .GetQueryable()
                .FirstOrDefaultAsync(s => s.Id == scheduleId && !s.IsDeleted);

            if (schedule == null)
            {
                return BaseResponse<bool>.ErrorResult("Không tìm thấy lịch làm việc");
            }

            if (IsEmployeeWorking(schedule.Timestamp, schedule.StartTime, schedule.EndTime))
            {
                return BaseResponse<bool>.ErrorResult(
                    "Không thể thay đổi lịch làm việc trong khoảng thời gian nhân viên đang làm việc");
            }

            return BaseResponse<bool>.SuccessResult(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi kiểm tra thời gian làm việc");
            throw;
        }
    }

    private async Task InvalidateEmployeeScheduleCache(Guid employeeId)
    {
        try
        {
            var employee = await _unitOfWork.GetRepositoryByEntity<Employee>()
                .GetQueryable()
                .AsNoTracking()
                .Where(e => e.Id == employeeId && !e.IsDeleted)
                .Select(e => new { e.CustomerID })
                .FirstOrDefaultAsync();

            if (employee != null)
            {
                var keys = new List<string>();

                var employeeSchedules = await _unitOfWork.GetRepositoryByEntity<EmployeeSchedule>()
                    .GetQueryable()
                    .AsNoTracking()
                    .Where(s => s.EmployeeID == employeeId && !s.IsDeleted)
                    .Select(s => new { s.Id, s.Timestamp })
                    .ToListAsync();

                var uniqueYearMonths = new HashSet<(int Year, int Month)>();

                foreach (var schedule in employeeSchedules)
                {
                    // Thêm key cho chi tiết lịch trình
                    keys.Add($"employee_schedule_{employee.CustomerID}_{schedule.Id}");
                    keys.Add($"customer_schedule_{employee.CustomerID}_{schedule.Id}");

                    uniqueYearMonths.Add((schedule.Timestamp.Year, schedule.Timestamp.Month));
                }

                DateTime now = DateTime.Today;
                uniqueYearMonths.Add((now.Year, now.Month));

                DateTime nextMonth = now.AddMonths(1);
                uniqueYearMonths.Add((nextMonth.Year, nextMonth.Month));

                foreach (var (year, month) in uniqueYearMonths)
                {
                    var firstDayOfMonth = new DateTime(year, month, 1);
                    var lastDayOfMonth = firstDayOfMonth.AddMonths(1).AddDays(-1);

                    keys.Add(
                        $"employee_schedules_{employee.CustomerID}_{firstDayOfMonth:yyyyMMdd}_{lastDayOfMonth:yyyyMMdd}");

                    DateTime currentWeekStart = firstDayOfMonth;
                    while (currentWeekStart <= lastDayOfMonth)
                    {
                        DateTime currentWeekEnd = currentWeekStart.AddDays(6);
                        if (currentWeekEnd > lastDayOfMonth)
                            currentWeekEnd = lastDayOfMonth;

                        keys.Add(
                            $"employee_schedules_{employee.CustomerID}_{currentWeekStart:yyyyMMdd}_{currentWeekEnd:yyyyMMdd}");

                        currentWeekStart = currentWeekStart.AddDays(7);
                    }
                }

                if (keys.Any())
                {
                    await InvalidateCache(keys.ToArray());
                    _logger.LogInformation("Invalidated {Count} cache entries for employee {EmployeeId}",
                        keys.Count, employeeId);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error invalidating schedule cache for employee {EmployeeId}", employeeId);
        }
    }

    protected async Task InvalidateCache(params string[] keys)
    {
        try
        {
            var tasks = keys.Select(key => _cache.RemoveAsync(key));
            await Task.WhenAll(tasks);
            _logger.LogInformation("Cache invalidated for keys: {Keys}", string.Join(", ", keys));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error invalidating cache for keys: {Keys}", string.Join(", ", keys));
        }
    }

    private string Compress(string data)
    {
        var bytes = Encoding.UTF8.GetBytes(data);
        using var msi = new MemoryStream(bytes);
        using var mso = new MemoryStream();
        using (var gs = new GZipStream(mso, CompressionMode.Compress))
        {
            msi.CopyTo(gs);
        }

        return Convert.ToBase64String(mso.ToArray());
    }

    private string Decompress(string data)
    {
        var bytes = Convert.FromBase64String(data);
        using var msi = new MemoryStream(bytes);
        using var mso = new MemoryStream();
        using (var gs = new GZipStream(msi, CompressionMode.Decompress))
        {
            gs.CopyTo(mso);
        }

        return Encoding.UTF8.GetString(mso.ToArray());
    }

    protected async Task<T> GetFromCacheOrDatabase<T>(
        string cacheKey,
        Func<Task<T>> getDatabaseData)
    {
        try
        {
            var cachedData = await _cache.GetStringAsync(cacheKey);
            if (!string.IsNullOrEmpty(cachedData))
            {
                // Decompress và deserialize
                var decompressedData = Decompress(cachedData);
                return JsonConvert.DeserializeObject<T>(decompressedData, _jsonSettings);
            }

            var data = await getDatabaseData();
            if (data != null)
            {
                var serializedData = JsonConvert.SerializeObject(data, _jsonSettings);
                var compressedData = Compress(serializedData);

                var options = new DistributedCacheEntryOptions()
                    .SetAbsoluteExpiration(_cacheExpiration);

                await _cache.SetStringAsync(cacheKey, compressedData, options);
            }

            return data;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error accessing cache for key {CacheKey}", cacheKey);
            return await getDatabaseData();
        }
    }

    private async Task<List<string>> GetCacheKeysByPattern(string pattern)
    {
        return new List<string>();
    }

    private Guid GetCurrentCustomerId()
    {
        var uidClaim = _httpContextAccessor.HttpContext?.User.Claims
            .FirstOrDefault(c => c.Type == "uid");

        if (uidClaim == null || !Guid.TryParse(uidClaim.Value, out var userId))
        {
            throw new UnauthorizedAccessException("Người dùng không xác thực");
        }

        return userId;
    }

    public async Task<Guid?> GetCurrentEmployeeIDAsync()
    {
        try
        {
            var empIdClaim = _httpContextAccessor.HttpContext?.User.Claims
                .FirstOrDefault(c => c.Type == "empId");

            if (empIdClaim != null && Guid.TryParse(empIdClaim.Value, out var parsedEmpId))
            {
                _logger.LogInformation("Found employee ID from claim: {EmployeeId}", parsedEmpId);
                return parsedEmpId;
            }

            var uidClaim = _httpContextAccessor.HttpContext?.User.Claims
                .FirstOrDefault(c => c.Type == "uid");

            if (uidClaim != null && Guid.TryParse(uidClaim.Value, out var userId))
            {
                _logger.LogInformation("Looking up employee ID from user ID: {UserId}", userId);

                var employee = await _unitOfWork.GetRepositoryByEntity<Employee>()
                    .GetQueryable()
                    .AsNoTracking()
                    .Where(e => e.CustomerID == userId && !e.IsDeleted)
                    .Select(e => e.Id)
                    .FirstOrDefaultAsync();

                if (employee != Guid.Empty)
                {
                    _logger.LogInformation("Found employee ID from database: {EmployeeId}", employee);
                    return employee;
                }
            }

            _logger.LogWarning("Could not find employee ID from claims or database");
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving current employee ID");
            return null;
        }
    }

    private async Task<BaseResponse<bool>> ValidateEmployeeOwnership(Guid employeeId, Guid userId, bool isAdmin, bool isOwner)
    {
        try
        {
            if (isAdmin || isOwner)
            {
                return BaseResponse<bool>.SuccessResult(true);
            }

            // Lấy thông tin của nhân viên
            var employee = await _unitOfWork.GetRepositoryByEntity<Employee>()
                .GetQueryable()
                .Include(e => e.Company)
                .ThenInclude(c => c.Organization)
                .FirstOrDefaultAsync(e => e.Id == employeeId && !e.IsDeleted);

            if (employee == null)
            {
                return BaseResponse<bool>.ErrorResult("Không tìm thấy thông tin nhân viên");
            }

            // Kiểm tra xem người dùng có phải là CompanyManager hoặc LocationManager không
            var isMember = await _unitOfWork.GetRepositoryByEntity<OrganizationMember>().GetQueryable()
                .AnyAsync(m => m.OrganizationId == employee.Company.OrganizationID
                      && m.UserId == userId
                      && m.IsActive
                      && !m.IsDeleted
                      && (m.MemberRole == OrganizationMemberRole.CompanyManager
                          || m.MemberRole == OrganizationMemberRole.LocationManager));

            if (!isMember)
            {
                return BaseResponse<bool>.ErrorResult("Bạn không có quyền truy cập thông tin nhân viên này");
            }

            return BaseResponse<bool>.SuccessResult(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi xác thực quyền truy cập nhân viên cho người dùng {UserId}", userId);
            throw;
        }
    }

    private Guid GetCurrentUserId()
    {
        return Guid.Parse(UserHelper.GetCurrentUserId(_httpContextAccessor.HttpContext));
    }

    private string GenerateCode(string prefix, int length = 6)
    {
        try
        {
            // Get current date components
            var now = DateTime.Now;
            var year = now.Year.ToString().Substring(2); // Get last 2 digits of year
            var month = now.Month.ToString().PadLeft(2, '0');
            var day = now.Day.ToString().PadLeft(2, '0');

            // Get current count of entities for today
            var today = now.Date;
            var tomorrow = today.AddDays(1);
            var currentCount = _unitOfWork.GetRepositoryByEntity<EmployeeSchedule>()
                .GetQueryable()
                .Count(e => e.CreatedDate >= today && e.CreatedDate < tomorrow);

            // Generate sequence number
            var sequence = (currentCount + 1).ToString().PadLeft(length, '0');

            // Format: PREFIX-YYMMDD-SEQUENCE
            return $"{prefix}-{year}{month}{day}-{sequence}";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating code for {EntityType}", typeof(EmployeeSchedule).Name);
            return null;
        }
    }

    private DateTime GetLocalTime()
    {
        return DateTime.Now;
    }

    #endregion
}