using AutoMapper;
using BusinessLogicLayer.Models.Requests;
using BusinessLogicLayer.ServiceContracts;
using FluentValidation;
using FluentValidation.Results;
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
    private readonly IValidator<CreateOrUpdateEmployeeScheduleRequest> _createOrUpdateEmployeeScheduleValidator;

    public EmployeeScheduleService(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ILogger<EmployeeScheduleService> logger,
        IHttpContextAccessor httpContextAccessor,
        IValidator<CreateOrUpdateEmployeeScheduleRequest> createOrUpdateEmployeeScheduleValidator)
    {
        _unitOfWork = unitOfWork;
        _createOrUpdateEmployeeScheduleValidator = createOrUpdateEmployeeScheduleValidator;
        _logger = logger;
        _mapper = mapper;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task<BaseResponse<List<EmployeeScheduleResponse>>> CreateBatchAsync(
        List<CreateOrUpdateEmployeeScheduleRequest> requests)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (!await ValidateCustomerAccess(userId))
            {
                return BaseResponse<List<EmployeeScheduleResponse>>.ErrorResult("Truy cập bị từ chối");
            }

            if (requests == null)
                throw new ArgumentNullException(nameof(requests));

            foreach (var request in requests)
            {
                var validationResult = await _createOrUpdateEmployeeScheduleValidator.ValidateAsync(request);
                if (!validationResult.IsValid)
                {
                    var errors = string.Join(", ", validationResult.Errors.Select(e => e.ErrorMessage));
                    _logger.LogWarning("Dữ liệu không hợp lệ: {Errors}", errors);
                    return BaseResponse<List<EmployeeScheduleResponse>>.ErrorResult(errors);
                }
            }

            var schedules = new List<EmployeeSchedule>();
            var scheduleAssignments = new List<EmployeeScheduleAssigment>();

            foreach (var request in requests)
            {
                var employeeValidation = await ValidateEmployee(request.EmployeeID, userId);
                if (!employeeValidation.Success)
                {
                    return BaseResponse<List<EmployeeScheduleResponse>>.ErrorResult(employeeValidation.Message);
                }

                var dailyScheduleValidation = await ValidateEmployeeDailySchedule(
                    request.EmployeeID,
                    request.Timestamp);
                if (!dailyScheduleValidation.Success)
                {
                    return BaseResponse<List<EmployeeScheduleResponse>>.ErrorResult(dailyScheduleValidation.Message);
                }

                var scheduleTypeValidation = await ValidateScheduleTypeAndHours(request);
                if (!scheduleTypeValidation.Success)
                {
                    return BaseResponse<List<EmployeeScheduleResponse>>.ErrorResult(scheduleTypeValidation.Message);
                }

                var timeSlotValidation = await ValidateTimeSlot(request.TimeSlotID, userId);
                if (!timeSlotValidation.Success)
                {
                    return BaseResponse<List<EmployeeScheduleResponse>>.ErrorResult(timeSlotValidation.Message);
                }

                var timeSlot = await _unitOfWork.GetRepositoryByEntity<TimeSlot>()
                    .GetQueryable()
                    .FirstOrDefaultAsync(ts => ts.Id == request.TimeSlotID && !ts.IsDeleted);

                var schedule = new EmployeeSchedule
                {
                    EmployeeID = request.EmployeeID,
                    Timestamp = request.Timestamp,
                    WorkingHours = request.WorkingHours,
                    ScheduleType = request.ScheduleType,
                    Code = GenerateCode(typeof(EmployeeSchedule).Name.ToUpper()),
                    CreatedDate = GetLocalTime()
                };
                schedules.Add(schedule);

                var scheduleAssignment = new EmployeeScheduleAssigment
                {
                    TimeSlotId = request.TimeSlotID,
                    AssignedDate = request.Timestamp.Date
                };
                scheduleAssignments.Add(scheduleAssignment);
            }

            await _unitOfWork.GetRepositoryByEntity<EmployeeSchedule>().AddRangeAsync(schedules);
            var result = await _unitOfWork.SaveChangesAsync();

            if (!result)
            {
                return BaseResponse<List<EmployeeScheduleResponse>>.ErrorResult("Lỗi khi lưu lịch trình");
            }

            for (int i = 0; i < schedules.Count; i++)
            {
                scheduleAssignments[i].EmployeeScheduleId = schedules[i].Id;
            }

            await _unitOfWork.GetRepositoryByEntity<EmployeeScheduleAssigment>().AddRangeAsync(scheduleAssignments);
            result = await _unitOfWork.SaveChangesAsync();

            if (!result)
            {
                return BaseResponse<List<EmployeeScheduleResponse>>.ErrorResult("Lỗi khi lưu lịch trình được đánh dấu");
            }

            var responses = _mapper.Map<List<EmployeeScheduleResponse>>(schedules);
            return BaseResponse<List<EmployeeScheduleResponse>>.SuccessResult(responses);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi tạo lịch trình hàng loạt");
            return BaseResponse<List<EmployeeScheduleResponse>>.ErrorResult("Lỗi khi tạo lịch trình hàng loạt");
        }
    }

    public async Task<BaseResponse<EmployeeScheduleResponse>> UpdateAsync(
        Guid scheduleId,
        CreateOrUpdateEmployeeScheduleRequest request)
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

            ValidationResult createOrUpdateEmployeeScheduleRequestValidationResult =
                await _createOrUpdateEmployeeScheduleValidator.ValidateAsync(request);
            if (!createOrUpdateEmployeeScheduleRequestValidationResult.IsValid)
            {
                string errors = string.Join(", ",
                    createOrUpdateEmployeeScheduleRequestValidationResult.Errors
                        .Select(temp => temp.ErrorMessage));
                throw new ArgumentException(errors);
            }

            var employeeValidation = await ValidateEmployee(request.EmployeeID, userId);
            if (!employeeValidation.Success)
            {
                return BaseResponse<EmployeeScheduleResponse>.ErrorResult(employeeValidation.Message);
            }

            var dailyScheduleValidation = await ValidateEmployeeDailySchedule(
                request.EmployeeID,
                request.Timestamp,
                scheduleId);
            if (!dailyScheduleValidation.Success)
            {
                return BaseResponse<EmployeeScheduleResponse>.ErrorResult(dailyScheduleValidation.Message);
            }

            var overlapValidation = await ValidateEmployeeScheduleOverlap(
                request.EmployeeID,
                request.Timestamp,
                request.WorkingHours,
                scheduleId);
            if (!overlapValidation.Success)
            {
                return BaseResponse<EmployeeScheduleResponse>.ErrorResult(overlapValidation.Message);
            }

            var scheduleTypeValidation = await ValidateScheduleTypeAndHours(request);
            if (!scheduleTypeValidation.Success)
            {
                return BaseResponse<EmployeeScheduleResponse>.ErrorResult(scheduleTypeValidation.Message);
            }

            // Validate TimeSlot
            var timeSlotValidation = await ValidateTimeSlot(request.TimeSlotID, userId);
            if (!timeSlotValidation.Success)
            {
                return BaseResponse<EmployeeScheduleResponse>.ErrorResult(timeSlotValidation.Message);
            }

            var existingSchedule = await _unitOfWork.GetRepositoryByEntity<EmployeeSchedule>()
                .GetQueryable()
                .Include(s => s.EmployeeScheduleAssigments)
                .FirstOrDefaultAsync(s => s.Id == scheduleId && !s.IsDeleted);

            if (existingSchedule == null)
            {
                return BaseResponse<EmployeeScheduleResponse>.ErrorResult("Không tìm thấy lịch làm việc");
            }

            var timeSlot = await _unitOfWork.GetRepositoryByEntity<TimeSlot>()
                .GetQueryable()
                .FirstOrDefaultAsync(ts => ts.Id == request.TimeSlotID && !ts.IsDeleted);

            // Update existing schedule
            existingSchedule.EmployeeID = request.EmployeeID;
            existingSchedule.Timestamp = request.Timestamp;
            existingSchedule.WorkingHours = request.WorkingHours;
            existingSchedule.ScheduleType = request.ScheduleType;
            existingSchedule.LastUpdatedDate = GetLocalTime();

            if (existingSchedule.EmployeeScheduleAssigments.Any())
            {
                var existingAssignment = existingSchedule.EmployeeScheduleAssigments.First();
                existingAssignment.TimeSlotId = request.TimeSlotID;
                existingAssignment.AssignedDate = request.Timestamp.Date;
                await _unitOfWork.GetRepositoryByEntity<EmployeeScheduleAssigment>().UpdateAsync(existingAssignment);
            }
            else
            {
                var newAssignment = new EmployeeScheduleAssigment
                {
                    EmployeeScheduleId = existingSchedule.Id,
                    TimeSlotId = request.TimeSlotID,
                    AssignedDate = request.Timestamp.Date
                };
                await _unitOfWork.GetRepositoryByEntity<EmployeeScheduleAssigment>().AddAsync(newAssignment);
            }

            await _unitOfWork.GetRepositoryByEntity<EmployeeSchedule>().UpdateAsync(existingSchedule);
            var result = await _unitOfWork.SaveChangesAsync();

            if (!result)
            {
                return BaseResponse<EmployeeScheduleResponse>.ErrorResult("Lỗi khi cập nhật lịch làm việc");
            }

            var response = _mapper.Map<EmployeeScheduleResponse>(existingSchedule);
            return BaseResponse<EmployeeScheduleResponse>.SuccessResult(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi cập nhật lịch làm việc");
            return BaseResponse<EmployeeScheduleResponse>.ErrorResult("Đã xảy ra lỗi khi cập nhật lịch làm việc");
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

    private async Task<BaseResponse<bool>> ValidateScheduleTypeAndHours(CreateOrUpdateEmployeeScheduleRequest request)
    {
        if (request.WorkingHours > OVERTIME_THRESHOLD && request.ScheduleType == ScheduleType.REGULAR)
        {
            return BaseResponse<bool>.ErrorResult(
                $"Số giờ làm việc vượt quá {OVERTIME_THRESHOLD} giờ, loại lịch phải là OVERTIME");
        }

        return BaseResponse<bool>.SuccessResult(true);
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

    private async Task<BaseResponse<bool>> ValidateTimeSlot(Guid timeSlotId, Guid userId)
    {
        try
        {
            // Lấy tất cả organizations của user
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

            // Lấy companies thuộc các organizations của user
            var companyIds = await _unitOfWork.GetRepositoryByEntity<Company>()
                .GetQueryable()
                .Where(c => userOrganizations.Contains(c.OrganizationID) && !c.IsDeleted)
                .Select(c => c.Id)
                .ToListAsync();

            // Kiểm tra TimeSlot
            var timeSlot = await _unitOfWork.GetRepositoryByEntity<TimeSlot>()
                .GetQueryable()
                .Include(ts => ts.Location)
                .ThenInclude(l => l.Company)
                .FirstOrDefaultAsync(ts => ts.Id == timeSlotId && !ts.IsDeleted);

            if (timeSlot == null)
            {
                return BaseResponse<bool>.ErrorResult("TimeSlot không tồn tại hoặc đã bị xóa");
            }

            if (!companyIds.Contains(timeSlot.Location.CompanyID))
            {
                _logger.LogWarning(
                    "TimeSlot không thuộc về companies của user. TimeSlot: {TimeSlotId}, Location: {Location}",
                    timeSlotId,
                    $"{timeSlot.Location.Address}, {timeSlot.Location.District}, {timeSlot.Location.City}");
                return BaseResponse<bool>.ErrorResult("TimeSlot không thuộc về tổ chức của bạn");
            }

            return BaseResponse<bool>.SuccessResult(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi xác thực thời gian cho người dùng {UserId}", userId);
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
                            !s.IsDeleted &&
                            s.Timestamp.Date == timestamp.Date);

            if (excludeScheduleId.HasValue)
            {
                query = query.Where(s => s.Id != excludeScheduleId.Value);
            }

            var existingSchedule = await query.FirstOrDefaultAsync();

            if (existingSchedule != null)
            {
                return BaseResponse<bool>.ErrorResult(
                    $"Nhân viên đã được phân công lịch làm việc vào ngày {timestamp.Date:dd/MM/yyyy}");
            }

            return BaseResponse<bool>.SuccessResult(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi xác thực lịch trình chồng chéo cho nhân viên {EmployeeId}", employeeId);
            throw;
        }
    }

    private async Task<BaseResponse<bool>> ValidateEmployeeScheduleOverlap(
        Guid employeeId,
        DateTime timestamp,
        double workingHours,
        Guid? excludeScheduleId = null)
    {
        try
        {
            var startTime = timestamp;
            var endTime = timestamp.AddHours(workingHours);

            var query = _unitOfWork.GetRepositoryByEntity<EmployeeSchedule>()
                .GetQueryable()
                .Where(s => s.EmployeeID == employeeId &&
                            !s.IsDeleted);

            if (excludeScheduleId.HasValue)
            {
                query = query.Where(s => s.Id != excludeScheduleId.Value);
            }

            var hasOverlap = await query.AnyAsync(s =>
                (startTime >= s.Timestamp && startTime < s.Timestamp.AddHours(s.WorkingHours)) ||
                (endTime > s.Timestamp && endTime <= s.Timestamp.AddHours(s.WorkingHours)) ||
                (startTime <= s.Timestamp && endTime >= s.Timestamp.AddHours(s.WorkingHours))
            );

            if (hasOverlap)
            {
                return BaseResponse<bool>.ErrorResult(
                    "Nhân viên đã có lịch làm việc trong khoảng thời gian này");
            }

            return BaseResponse<bool>.SuccessResult(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi xác thực lịch trình chồng chéo cho nhân viên {EmployeeId}", employeeId);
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
            _logger.LogError(ex, "Error generating code for {EntityType}", typeof(TimeSlot).Name);
            return null;
        }
    }

    private DateTime GetLocalTime()
    {
        return DateTime.Now;
    }

    #endregion
}