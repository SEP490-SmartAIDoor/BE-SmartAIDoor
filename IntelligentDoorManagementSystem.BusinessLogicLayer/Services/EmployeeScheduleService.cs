using AutoMapper;
using BusinessLogicLayer.Models.Requests;
using BusinessLogicLayer.ServiceContracts;
using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.EmployeeScheduleResponse;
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

    public EmployeeScheduleService(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ILogger<EmployeeScheduleService> logger,
        IHttpContextAccessor httpContextAccessor,
        IValidator<CreateEmployeeScheduleRequest> createEmployeeScheduleValidator,
        IValidator<UpdateEmployeeScheduleRequest> updateEmployeeScheduleValidator)
    {
        _unitOfWork = unitOfWork;
        _createEmployeeScheduleValidator = createEmployeeScheduleValidator;
        _updateEmployeeScheduleValidator = updateEmployeeScheduleValidator;
        _logger = logger;
        _mapper = mapper;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task<BaseResponse<EmployeeScheduleResponse>> GetByIdAsync(Guid id)
    {
        try
        {
            var schedule = await _unitOfWork.GetRepositoryByEntity<EmployeeSchedule>()
                .GetQueryable()
                .Include(s => s.Employee)
                .Include(s => s.Location)
                .FirstOrDefaultAsync(s => s.Id == id && !s.IsDeleted);

            if (schedule == null)
            {
                return BaseResponse<EmployeeScheduleResponse>.ErrorResult("Không tìm thấy lịch làm việc");
            }

            var response = _mapper.Map<EmployeeScheduleResponse>(schedule);
            return BaseResponse<EmployeeScheduleResponse>.SuccessResult(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi lấy lịch làm việc");
            return BaseResponse<EmployeeScheduleResponse>.ErrorResult("Đã xảy ra lỗi khi lấy lịch làm việc");
        }
    }

    public async Task<BaseResponse<List<EmployeeScheduleResponse>>> CreateBatchAsync(
        List<CreateEmployeeScheduleRequest> requests)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (!await ValidateCustomerAccess(userId))
            {
                return BaseResponse<List<EmployeeScheduleResponse>>.ErrorResult("Truy cập bị từ chối");
            }

            if (requests == null || !requests.Any())
            {
                return BaseResponse<List<EmployeeScheduleResponse>>.ErrorResult(
                    "Danh sách lịch làm việc không được trống");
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
                        userId, request.EmployeeID);
                    return BaseResponse<List<EmployeeScheduleResponse>>.ErrorResult(
                        $"Không thể tạo lịch làm việc vào ngày {request.Timestamp.DayOfWeek}");
                }

                // Get employee với location
                var (employee, errorMessage) = await GetEmployeeWithLocation(request.EmployeeID);
                if (employee == null)
                {
                    return BaseResponse<List<EmployeeScheduleResponse>>.ErrorResult(errorMessage);
                }

                // Validate employee thuộc về organization của user
                var employeeValidation = await ValidateEmployee(request.EmployeeID, userId);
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

                // Tạo schedule mới
                var schedule = new EmployeeSchedule
                {
                    EmployeeID = request.EmployeeID,
                    LocationID = employee.Company.Location.Id, // Lấy location từ company của employee
                    Timestamp = request.Timestamp,
                    Title = request.Title,
                    StartTime = request.StartTime,
                    EndTime = request.EndTime,
                    ScheduleType = request.ScheduleType,
                    Code = GenerateCode(typeof(EmployeeSchedule).Name.ToUpper()),
                    CreatedDate = GetLocalTime()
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
            var userId = GetCurrentUserId();
            if (!await ValidateCustomerAccess(userId))
            {
                return BaseResponse<EmployeeScheduleResponse>.ErrorResult("Truy cập bị từ chối");
            }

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
                .Include(s => s.Location)
                .Include(s => s.Employee)
                .FirstOrDefaultAsync(s => s.Id == scheduleId && !s.IsDeleted);

            if (existingSchedule == null)
            {
                return BaseResponse<EmployeeScheduleResponse>.ErrorResult("Không tìm thấy lịch làm việc");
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
                    userId);
                return BaseResponse<EmployeeScheduleResponse>.ErrorResult(
                    $"Không thể cập nhật lịch làm việc vào ngày {request.Timestamp.DayOfWeek}");
            }

            // 5. Validate employee
            var employeeValidation = await ValidateEmployee(existingSchedule.EmployeeID, userId);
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

            await _unitOfWork.GetRepositoryByEntity<EmployeeSchedule>().UpdateAsync(existingSchedule);
            var result = await _unitOfWork.SaveChangesAsync();

            if (!result)
            {
                return BaseResponse<EmployeeScheduleResponse>.ErrorResult("Lỗi khi cập nhật lịch làm việc");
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
            var userId = GetCurrentUserId();
            if (!await ValidateCustomerAccess(userId))
            {
                return BaseResponse<bool>.ErrorResult("Truy cập bị từ chối");
            }

            var schedule = await _unitOfWork.GetRepositoryByEntity<EmployeeSchedule>()
                .GetQueryable()
                .Include(s => s.Employee)
                .FirstOrDefaultAsync(s => s.Id == scheduleId && !s.IsDeleted);

            if (schedule == null)
            {
                return BaseResponse<bool>.ErrorResult("Không tìm thấy lịch làm việc");
            }

            // Validate employee thuộc về organization của user
            var employeeValidation = await ValidateEmployee(schedule.EmployeeID, userId);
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

            return BaseResponse<bool>.SuccessResult(true, "Xóa lịch làm việc thành công");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi xóa lịch làm việc");
            return BaseResponse<bool>.ErrorResult("Đã xảy ra lỗi khi xóa lịch làm việc");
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

    private Guid GetCurrentUserId()
    {
        var uidClaim = _httpContextAccessor.HttpContext?.User.Claims
            .FirstOrDefault(c => c.Type == "uid");

        if (uidClaim == null || !Guid.TryParse(uidClaim.Value, out var userId))
        {
            throw new UnauthorizedAccessException("Người dùng không xác thực");
        }

        return userId;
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