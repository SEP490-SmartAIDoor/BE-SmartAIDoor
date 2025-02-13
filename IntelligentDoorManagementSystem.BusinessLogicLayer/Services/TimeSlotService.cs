using AutoMapper;
using BusinessLogicLayer.Models.Requests.TimeSlotRequest;
using BusinessLogicLayer.ServiceContracts;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.TimeSlotResponse;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks.Interfaces;

namespace BusinessLogicLayer.Services;

public class TimeSlotService : ITimeSlotService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ILogger<TimeSlotService> _logger;
    private readonly IValidator<CreateTimeSlotLocationRequest> _createTimeSlotValidator;
    private readonly IValidator<UpdateTimeSlotLocationRequest> _updateTimeSlotValidator;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public TimeSlotService(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ILogger<TimeSlotService> logger,
        IHttpContextAccessor httpContextAccessor,
        IValidator<CreateTimeSlotLocationRequest> createTimeSlotValidator,
        IValidator<UpdateTimeSlotLocationRequest> updateTimeSlotValidator)
    {
        _mapper = mapper;
        _unitOfWork = unitOfWork;
        _logger = logger;
        _httpContextAccessor = httpContextAccessor;
        _createTimeSlotValidator = createTimeSlotValidator;
        _updateTimeSlotValidator = updateTimeSlotValidator;
    }

    public async Task<BaseResponse<List<TimeSlotLocationResponse>>> CreateBatchAsync(
        List<CreateTimeSlotLocationRequest> requests)
    {
        try
        {
            var userId = GetCurrentUserId();

            if (!await ValidateCustomerRole(userId))
            {
                _logger.LogError("Người dùng {UserId} không phải là khách hàng", userId);
                return BaseResponse<List<TimeSlotLocationResponse>>.ErrorResult(
                    "Truy cập bị từ chối. Bạn không phải là khách hàng");
            }

            if (requests == null)
                throw new ArgumentNullException(nameof(requests));

            foreach (var request in requests)
            {
                var validationResult = await _createTimeSlotValidator.ValidateAsync(request);
                if (!validationResult.IsValid)
                {
                    var errors = string.Join(", ", validationResult.Errors.Select(e => e.ErrorMessage));
                    _logger.LogWarning("Dữ liệu không hợp lệ: {Errors}", errors);
                    return BaseResponse<List<TimeSlotLocationResponse>>.ErrorResult(errors);
                }
            }

            var locationIds = requests.Select(r => r.LocationID).Distinct().ToList();
            var locations = await ValidateLocations(locationIds, userId);
            if (!locations.IsValid)
            {
                return BaseResponse<List<TimeSlotLocationResponse>>.ErrorResult(locations.ErrorMessage);
            }

            foreach (var request in requests)
            {
                var validation = await ValidateExistingTimeSlot(request.LocationID, request.DayOfWeek);
                if (!validation.IsValid)
                {
                    _logger.LogError(
                        "Lỗi tạo TimeSlot - Trùng lịch làm việc cho LocationId: {LocationId}, DayOfWeek: {DayOfWeek}",
                        request.LocationID,
                        request.DayOfWeek);

                    return BaseResponse<List<TimeSlotLocationResponse>>.ErrorResult(validation.ErrorMessage);
                }
            }

            var timeSlots = _mapper.Map<List<TimeSlot>>(requests);
            foreach (var timeSlot in timeSlots)
            {
                timeSlot.Id = Guid.NewGuid();
                timeSlot.Code = GenerateCode(typeof(TimeSlot).Name.ToUpper());
                timeSlot.CreatedBy = "CUSTOMER";
                timeSlot.CreatedDate = GetLocalTime();
            }

            await _unitOfWork.GetRepositoryByEntity<TimeSlot>().AddRangeAsync(timeSlots);
            var result = await _unitOfWork.SaveChangesAsync();

            if (!result)
            {
                _logger.LogError("Lỗi khi lưu khung giờ làm việc cho user {locationIds}", locationIds);
                return BaseResponse<List<TimeSlotLocationResponse>>.ErrorResult(
                    "Lỗi khi lưu khung giờ làm việc");
            }

            var responses = _mapper.Map<List<TimeSlotLocationResponse>>(timeSlots);
            return BaseResponse<List<TimeSlotLocationResponse>>.SuccessResult(null, "TimeSlot tạo mới thành công");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi tạo khung giờ làm việc");
            return BaseResponse<List<TimeSlotLocationResponse>>.ErrorResult(
                "Đã xảy ra lỗi khi tạo khung giờ làm việc");
        }
    }

    public async Task<BaseResponse<TimeSlotLocationResponse>> UpdateAsync(
        Guid id,
        UpdateTimeSlotLocationRequest request)
    {
        try
        {
            var userId = GetCurrentUserId();

            if (!await ValidateCustomerRole(userId))
            {
                _logger.LogError("Người dùng {UserId} không phải là khách hàng", userId);
                return BaseResponse<TimeSlotLocationResponse>.ErrorResult(
                    "Truy cập bị từ chối. Bạn không phải là khách hàng");
            }

            if (request == null)
                throw new ArgumentNullException(nameof(request));

            ValidationResult updateTimeSlotLocationRequestValidationResult =
                await _updateTimeSlotValidator.ValidateAsync(request);
            if (!updateTimeSlotLocationRequestValidationResult.IsValid)
            {
                string errors = string.Join(", ",
                    updateTimeSlotLocationRequestValidationResult.Errors
                        .Select(temp => temp.ErrorMessage));
                throw new ArgumentException(errors);
            }

            var existingTimeSlot = await _unitOfWork.GetRepositoryByEntity<TimeSlot>().GetQueryable()
                .Include(t => t.Location)
                .ThenInclude(l => l.Company)
                .FirstOrDefaultAsync(t => t.Id == id && !t.IsDeleted);

            if (existingTimeSlot == null)
            {
                _logger.LogError("Không tìm thấy khung giờ với ID {TimeSlotId}", id);
                return BaseResponse<TimeSlotLocationResponse>.ErrorResult(
                    "Không tìm thấy khung giờ cần cập nhật");
            }

            var currentLocations = await ValidateLocations(new List<Guid> { existingTimeSlot.LocationID }, userId);
            if (!currentLocations.IsValid)
            {
                return BaseResponse<TimeSlotLocationResponse>.ErrorResult(
                    "Bạn không có quyền cập nhật khung giờ của địa điểm này");
            }

            // Thay đổi ở đây: truyền userId thay vì organization.Id
            var newLocations = await ValidateLocations(new List<Guid> { request.LocationID }, userId);
            if (!newLocations.IsValid)
            {
                return BaseResponse<TimeSlotLocationResponse>.ErrorResult(newLocations.ErrorMessage);
            }

            var validation = await ValidateExistingTimeSlot(request.LocationID, request.DayOfWeek, id);
            if (!validation.IsValid)
            {
                _logger.LogError(
                    "Lỗi cập nhật TimeSlot {TimeSlotId} - Trùng lịch làm việc cho LocationId: {LocationID}, DayOfWeek: {DayOfWeek}",
                    id,
                    request.LocationID,
                    request.DayOfWeek);

                return BaseResponse<TimeSlotLocationResponse>.ErrorResult(validation.ErrorMessage);
            }

            // Update TimeSlot
            existingTimeSlot.LocationID = request.LocationID;
            existingTimeSlot.DayOfWeek = request.DayOfWeek;
            existingTimeSlot.StartTime = request.StartTime;
            existingTimeSlot.EndTime = request.EndTime;
            existingTimeSlot.LastUpdatedBy = "CUSTOMER";
            existingTimeSlot.LastUpdatedDate = GetLocalTime();

            await _unitOfWork.GetRepositoryByEntity<TimeSlot>().UpdateAsync(existingTimeSlot);
            var result = await _unitOfWork.SaveChangesAsync();

            if (!result)
            {
                _logger.LogError("Lỗi khi cập nhật khung giờ {TimeSlotId}", id);
                return BaseResponse<TimeSlotLocationResponse>.ErrorResult(
                    "Lỗi khi cập nhật khung giờ làm việc");
            }

            var response = _mapper.Map<TimeSlotLocationResponse>(existingTimeSlot);
            return BaseResponse<TimeSlotLocationResponse>.SuccessResult(
                null,
                "TimeSlot cập nhật thành công"
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi cập nhật khung giờ {TimeSlotId}", id);
            return BaseResponse<TimeSlotLocationResponse>.ErrorResult(
                "Đã xảy ra lỗi khi cập nhật khung giờ làm việc");
        }
    }

    public async Task<BaseResponse<bool>> DeleteAsync(Guid timeSlotId)
    {
        try
        {
            var userId = GetCurrentUserId();

            if (!await ValidateCustomerRole(userId))
            {
                _logger.LogError("Người dùng {UserId} không phải là khách hàng", userId);
                return BaseResponse<bool>.ErrorResult(
                    "Truy cập bị từ chối. Bạn không phải là khách hàng");
            }

            var timeSlot = await _unitOfWork.GetRepositoryByEntity<TimeSlot>()
                .GetQueryable()
                .Include(ts => ts.Location)
                .ThenInclude(l => l.Company)
                .Include(ts => ts.EmployeeScheduleAssigments)
                .FirstOrDefaultAsync(ts => ts.Id == timeSlotId && !ts.IsDeleted);

            if (timeSlot == null)
            {
                _logger.LogWarning("Không tìm thấy TimeSlot với Id {TimeSlotId}", timeSlotId);
                return BaseResponse<bool>.ErrorResult("Không tìm thấy khung giờ làm việc");
            }

            var locationValidation = await ValidateLocations(new List<Guid> { timeSlot.LocationID }, userId);
            if (!locationValidation.IsValid)
            {
                return BaseResponse<bool>.ErrorResult("Bạn không có quyền xóa khung giờ này");
            }

            if (timeSlot.EmployeeScheduleAssigments.Any(esa => !esa.IsDeleted))
            {
                _logger.LogWarning(
                    "TimeSlot {TimeSlotId} đang được sử dụng trong lịch làm việc của nhân viên",
                    timeSlotId);
                return BaseResponse<bool>.ErrorResult(
                    "Không thể xóa khung giờ đang được sử dụng trong lịch làm việc của nhân viên");
            }

            timeSlot.IsDeleted = true;
            timeSlot.LastUpdatedBy = "CUSTOMER";
            timeSlot.LastUpdatedDate = GetLocalTime();

            await _unitOfWork.GetRepositoryByEntity<TimeSlot>().UpdateAsync(timeSlot);
            var result = await _unitOfWork.SaveChangesAsync();

            if (!result)
            {
                _logger.LogError("Lỗi khi xóa TimeSlot {TimeSlotId}", timeSlotId);
                return BaseResponse<bool>.ErrorResult("Lỗi khi xóa khung giờ làm việc");
            }

            return BaseResponse<bool>.SuccessResult(true, "Xóa khung giờ làm việc thành công");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi xóa TimeSlot {TimeSlotId}", timeSlotId);
            return BaseResponse<bool>.ErrorResult("Đã xảy ra lỗi khi xóa khung giờ làm việc");
        }
    }

    #region Helper Method

    private async Task<(bool IsValid, string ErrorMessage)> ValidateExistingTimeSlot(
        Guid locationId,
        DayOfWeek dayOfWeek,
        Guid? timeSlotId = null)
    {
        var query = _unitOfWork.GetRepositoryByEntity<TimeSlot>()
            .GetQueryable()
            .Where(ts => ts.LocationID == locationId &&
                         ts.DayOfWeek == dayOfWeek &&
                         !ts.IsDeleted);

        // Nếu là update, loại trừ timeSlot hiện tại
        if (timeSlotId.HasValue)
        {
            query = query.Where(ts => ts.Id != timeSlotId.Value);
        }

        var existingTimeSlot = await query
            .Include(ts => ts.Location)
            .FirstOrDefaultAsync();

        if (existingTimeSlot != null)
        {
            var error =
                $"Địa điểm {existingTimeSlot.Location.Address} đã có lịch làm việc vào {existingTimeSlot.DayOfWeek} "
                + $"từ {existingTimeSlot.StartTime:hh\\:mm} đến {existingTimeSlot.EndTime:hh\\:mm}";

            _logger.LogWarning(
                "Phát hiện lịch trùng - LocationId: {LocationId}, DayOfWeek: {DayOfWeek}, " +
                "ExistingTimeSlot: Id={TimeSlotId}, StartTime={StartTime}, EndTime={EndTime}",
                locationId,
                dayOfWeek,
                existingTimeSlot.Id,
                existingTimeSlot.StartTime,
                existingTimeSlot.EndTime);

            return (false, error);
        }

        return (true, null);
    }

    private async Task<(bool IsValid, string ErrorMessage)> ValidateLocations(List<Guid> locationIds, Guid userId)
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
                return (false, "Không tìm thấy tổ chức của người dùng");
            }

            // Lấy tất cả companies thuộc các organizations của user
            var companyIds = await _unitOfWork.GetRepositoryByEntity<Company>()
                .GetQueryable()
                .Where(c => userOrganizations.Contains(c.OrganizationID) && !c.IsDeleted)
                .Select(c => c.Id)
                .ToListAsync();

            // Kiểm tra locations
            var locations = await _unitOfWork.GetRepositoryByEntity<Location>()
                .GetQueryable()
                .Include(l => l.Company)
                .Where(l => locationIds.Contains(l.Id) && !l.IsDeleted)
                .ToListAsync();

            if (locations.Count != locationIds.Count)
            {
                _logger.LogWarning("Một số locations không tồn tại. Expected: {Expected}, Found: {Found}",
                    locationIds.Count, locations.Count);
                return (false, "Một hoặc nhiều địa điểm không tồn tại");
            }

            var invalidLocations = locations
                .Where(l => !companyIds.Contains(l.CompanyID))
                .ToList();

            if (invalidLocations.Any())
            {
                var invalidAddresses = string.Join(", ",
                    invalidLocations.Select(l => $"{l.Address}, {l.District}, {l.City}"));
                _logger.LogWarning(
                    "Locations không thuộc về companies của user. Invalid locations: {InvalidLocations}",
                    invalidAddresses);
                return (false, "Một hoặc nhiều địa điểm không thuộc công ty của bạn");
            }

            return (true, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Vị trí xác nhận lỗi cho người dùng {UserId}", userId);
            throw;
        }
    }

    private async Task<bool> ValidateCustomerRole(Guid userId)
    {
        var userRole = _httpContextAccessor.HttpContext?.User.Claims
            .FirstOrDefault(c => c.Type == "r")?.Value;

        return userRole == "CUSTOMER";
    }

    private Guid GetCurrentUserId()
    {
        var uidClaim = _httpContextAccessor.HttpContext?.User.Claims
            .FirstOrDefault(c => c.Type == "uid");

        if (uidClaim == null || !Guid.TryParse(uidClaim.Value, out var userId))
        {
            throw new UnauthorizedAccessException("Người dùng không được xác thực");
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
            var currentCount = _unitOfWork.GetRepositoryByEntity<TimeSlot>()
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