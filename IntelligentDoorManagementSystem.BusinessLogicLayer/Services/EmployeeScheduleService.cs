using AutoMapper;
using BusinessLogicLayer.Models.Requests;
using BusinessLogicLayer.ServiceContracts;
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

    public EmployeeScheduleService(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ILogger<EmployeeScheduleService> logger,
        IHttpContextAccessor httpContextAccessor)
    {
        _unitOfWork = unitOfWork;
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

            var schedules = new List<EmployeeSchedule>();
            foreach (var request in requests)
            {
                var scheduleTypeValidation = await ValidateScheduleTypeAndHours(request);
                if (!scheduleTypeValidation.Success)
                {
                    return BaseResponse<List<EmployeeScheduleResponse>>.ErrorResult(scheduleTypeValidation.Message);
                }

                // Truyền userId thay vì organization.Id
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
                    Id = Guid.NewGuid(),
                    EmployeeID = request.EmployeeID,
                    Timestamp = request.Timestamp,
                    WorkingHours = request.WorkingHours,
                    ScheduleType = request.ScheduleType,
                    Code = GenerateCode(typeof(EmployeeSchedule).Name.ToUpper()),
                    CreatedDate = GetLocalTime(),
                    TimeSlots = new List<TimeSlot> { timeSlot }
                };
                schedules.Add(schedule);
            }

            await _unitOfWork.GetRepositoryByEntity<EmployeeSchedule>().AddRangeAsync(schedules);
            var result = await _unitOfWork.SaveChangesAsync();

            if (!result)
            {
                return BaseResponse<List<EmployeeScheduleResponse>>.ErrorResult("Error saving schedules");
            }

            var responses = _mapper.Map<List<EmployeeScheduleResponse>>(schedules);
            return BaseResponse<List<EmployeeScheduleResponse>>.SuccessResult(responses);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in creating batch schedules");
            return BaseResponse<List<EmployeeScheduleResponse>>.ErrorResult("Error creating batch schedules");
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
                return BaseResponse<EmployeeScheduleResponse>.ErrorResult("Access denied");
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
                .Include(s => s.TimeSlots)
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
            existingSchedule.TimeSlots = new List<TimeSlot> { timeSlot };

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
            _logger.LogError(ex, "Error validating TimeSlot for user {UserId}", userId);
            throw;
        }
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