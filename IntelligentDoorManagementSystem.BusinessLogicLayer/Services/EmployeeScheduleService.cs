using System.Linq.Expressions;
using AutoMapper;
using BusinessLogicLayer.Models.Requests;
using BusinessLogicLayer.Models.Requests.TimeSlotRequest;
using BusinessLogicLayer.ServiceContracts;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.EmployeeScheduleResponse;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.RepositoryContracts.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks.Interfaces;

namespace BusinessLogicLayer.Services;

public class EmployeeScheduleService :
    BaseService<EmployeeSchedule, EmployeeScheduleResponse, CreateOrUpdateEmployeeScheduleRequest>,
    IEmployeeScheduleService
{
    private readonly IUnitOfWork _unitOfWork;

    private readonly
        ILogger<BaseService<EmployeeSchedule, EmployeeScheduleResponse, CreateOrUpdateEmployeeScheduleRequest>> _logger;

    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IBaseRepository<Employee> _employeeRepository;
    private readonly IBaseRepository<Organization> _organizationRepository;
    private readonly IBaseRepository<Company> _companyRepository;
    private readonly IBaseRepository<Role> _roleRepository;
    private readonly IBaseRepository<UserRole> _userRoleRepository;

    public EmployeeScheduleService(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ILogger<EmployeeScheduleService> logger,
        IDistributedCache cache,
        IHttpContextAccessor httpContextAccessor) : base(unitOfWork, mapper, logger, cache)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
        _httpContextAccessor = httpContextAccessor;
        _employeeRepository = unitOfWork.GetRepositoryByEntity<Employee>();
        _organizationRepository = unitOfWork.GetRepositoryByEntity<Organization>();
        _companyRepository = unitOfWork.GetRepositoryByEntity<Company>();
        _roleRepository = unitOfWork.GetRepositoryByEntity<Role>();
        _userRoleRepository = unitOfWork.GetRepositoryByEntity<UserRole>();
    }

    public override async Task<BaseResponse<EmployeeScheduleResponse>> GetByIdAsync(Guid id)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (!await ValidateCustomerAccess(userId))
            {
                return BaseResponse<EmployeeScheduleResponse>.ErrorResult("Access denied");
            }

            var cacheKey = GetItemCacheKey(id);
            var response = await GetFromCacheOrDatabase<EmployeeScheduleResponse>(
                cacheKey,
                async () =>
                {
                    var schedule = await _repository.GetQueryable()
                        .Include(s => s.Employee)
                        .ThenInclude(e => e.Company)
                        .Include(s => s.TimeSlots)
                        .ThenInclude(t => t.Location)
                        .FirstOrDefaultAsync(s => s.Id == id && !s.IsDeleted);

                    if (schedule == null)
                        return null;

                    var organization = await GetUserOrganization(userId);
                    if (schedule.Employee.Company.OrganizationID != organization.Id)
                        return null;

                    return _mapper.Map<EmployeeScheduleResponse>(schedule);
                });

            if (response == null)
                return BaseResponse<EmployeeScheduleResponse>.ErrorResult("Schedule not found or access denied");

            return BaseResponse<EmployeeScheduleResponse>.SuccessResult(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting schedule by id {Id}", id);
            return BaseResponse<EmployeeScheduleResponse>.ErrorResult("Error retrieving schedule");
        }
    }

    public override async Task<BaseListResponse<EmployeeScheduleResponse>> GetPagedListAsync(
        Expression<Func<EmployeeSchedule, bool>> filter = null,
        string searchTerm = "",
        string orderBy = null,
        string includeProperties = null,
        int pageIndex = 1,
        int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (!await ValidateCustomerAccess(userId))
            {
                return BaseListResponse<EmployeeScheduleResponse>.ErrorResult("Access denied");
            }

            var organization = await GetUserOrganization(userId);
            var cacheKey = GetPagedCacheKey(pageIndex, pageSize, filter?.ToString(), orderBy);

            var pagedResult = await GetFromCacheOrDatabase<BaseListResponse<EmployeeScheduleResponse>>(
                cacheKey,
                async () =>
                {
                    var query = _repository.GetQueryable(cancellationToken)
                        .Include(s => s.Employee)
                        .ThenInclude(e => e.Company)
                        .Include(s => s.TimeSlots)
                        .ThenInclude(t => t.Location)
                        .Where(s => s.Employee.Company.OrganizationID == organization.Id && !s.IsDeleted);

                    if (!string.IsNullOrWhiteSpace(searchTerm))
                    {
                        searchTerm = searchTerm.Trim().ToLower();
                        query = query.Where(BuildSearchTermFilter(searchTerm));
                    }

                    if (filter != null)
                    {
                        query = query.Where(filter);
                    }

                    var totalCount = await query.CountAsync(cancellationToken);
                    var items = await query
                        .OrderByDescending(s => s.CreatedDate)
                        .Skip((pageIndex - 1) * pageSize)
                        .Take(pageSize)
                        .ToListAsync(cancellationToken);

                    var responses = _mapper.Map<List<EmployeeScheduleResponse>>(items);

                    return BaseListResponse<EmployeeScheduleResponse>.SuccessResult(
                        data: responses,
                        totalCount: totalCount,
                        pageSize: pageSize,
                        currentPage: pageIndex
                    );
                });

            return pagedResult;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting paged schedules");
            return BaseListResponse<EmployeeScheduleResponse>.ErrorResult("Error retrieving schedules");
        }
    }

    public async Task<BaseResponse<List<EmployeeScheduleResponse>>> CreateOrUpdateBatchAsync(
        CreateOrUpdateEmployeeScheduleRequest request)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (!await ValidateCustomerAccess(userId))
            {
                return BaseResponse<List<EmployeeScheduleResponse>>.ErrorResult("Access denied");
            }

            var organization = await GetUserOrganization(userId);
            if (!await ValidateEmployeeAccess(organization.Id, request.EmployeeIds))
            {
                return BaseResponse<List<EmployeeScheduleResponse>>.ErrorResult("Invalid employee access");
            }

            List<EmployeeSchedule> schedules;
            if (request.ScheduleID.HasValue)
            {
                // Update existing and create new if needed
                schedules = await UpdateBatchSchedules(request, organization.Id);
            }
            else
            {
                // Create all new
                schedules = await CreateBatchSchedules(request, organization.Id);
            }

            var result = await _unitOfWork.SaveChangesAsync();
            if (!result)
            {
                return BaseResponse<List<EmployeeScheduleResponse>>.ErrorResult("Error saving schedules");
            }

            await InvalidateCache(GetAllItemsCacheKey());
            await InvalidatePagedCache();

            var responses = _mapper.Map<List<EmployeeScheduleResponse>>(schedules);
            return BaseResponse<List<EmployeeScheduleResponse>>.SuccessResult(responses);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in batch operation");
            return BaseResponse<List<EmployeeScheduleResponse>>.ErrorResult("Error processing batch operation");
        }
    }

    #region Helper Method

    private async Task<List<EmployeeSchedule>> CreateBatchSchedules(
        CreateOrUpdateEmployeeScheduleRequest request,
        Guid organizationId)
    {
        var schedules = new List<EmployeeSchedule>();
        foreach (var employeeId in request.EmployeeIds)
        {
            var schedule = new EmployeeSchedule
            {
                EmployeeID = employeeId,
                Timestamp = request.Timestamp,
                WorkingHours = request.WorkingHours,
                ScheduleType = request.ScheduleType,
                Code = GenerateCode("SCH"),
                CreatedDate = GetLocalTime(),
                TimeSlots = request.TimeSlots.Select(ts => new TimeSlot
                {
                    LocationID = ts.LocationID,
                    DayOfWeek = ts.DayOfWeek,
                    Code = GenerateCode("TS"),
                    CreatedDate = GetLocalTime()
                }).ToList()
            };
            schedules.Add(schedule);
        }

        await _repository.AddRangeAsync(schedules);
        return schedules;
    }

    private async Task<List<EmployeeSchedule>> UpdateBatchSchedules(
        CreateOrUpdateEmployeeScheduleRequest request,
        Guid organizationId)
    {
        var schedules = new List<EmployeeSchedule>();

        // Update existing schedule
        var existingSchedule = await _repository.GetQueryable()
            .Include(s => s.TimeSlots)
            .FirstOrDefaultAsync(s => s.Id == request.ScheduleID);

        if (existingSchedule != null)
        {
            existingSchedule.Timestamp = request.Timestamp;
            existingSchedule.WorkingHours = request.WorkingHours;
            existingSchedule.ScheduleType = request.ScheduleType;
            existingSchedule.LastUpdatedDate = GetLocalTime();

            UpdateTimeSlots(existingSchedule, request.TimeSlots);
            await _repository.UpdateAsync(existingSchedule);
            schedules.Add(existingSchedule);
        }

        // Create new schedules for additional employees
        var newEmployeeIds = request.EmployeeIds
            .Where(id => id != existingSchedule?.EmployeeID)
            .ToList();

        if (newEmployeeIds.Any())
        {
            var newSchedules = await CreateBatchSchedules(
                new CreateOrUpdateEmployeeScheduleRequest
                {
                    EmployeeIds = newEmployeeIds,
                    Timestamp = request.Timestamp,
                    WorkingHours = request.WorkingHours,
                    ScheduleType = request.ScheduleType,
                    TimeSlots = request.TimeSlots
                },
                organizationId
            );
            schedules.AddRange(newSchedules);
        }

        return schedules;
    }

    private async Task<Organization> GetUserOrganization(Guid userId)
    {
        return await _organizationRepository.GetQueryable()
            .FirstOrDefaultAsync(o => o.UserID == userId && !o.IsDeleted);
    }

    private void UpdateTimeSlots(EmployeeSchedule schedule, List<TimeSlotRequest> timeSlots)
    {
        foreach (var timeSlot in timeSlots)
        {
            var existingSlot = schedule.TimeSlots
                .FirstOrDefault(ts => ts.Id == timeSlot.TimeSlotID);

            if (existingSlot != null)
            {
                existingSlot.LocationID = timeSlot.LocationID;
                existingSlot.DayOfWeek = timeSlot.DayOfWeek;
                existingSlot.LastUpdatedDate = GetLocalTime();
            }
            else
            {
                schedule.TimeSlots.Add(new TimeSlot
                {
                    LocationID = timeSlot.LocationID,
                    DayOfWeek = timeSlot.DayOfWeek,
                    Code = GenerateCode("TS"),
                    CreatedDate = GetLocalTime()
                });
            }
        }

        var slotsToRemove = schedule.TimeSlots
            .Where(ts => !timeSlots.Any(t => t.TimeSlotID == ts.Id))
            .ToList();

        foreach (var slot in slotsToRemove)
        {
            schedule.TimeSlots.Remove(slot);
        }
    }

    private async Task<bool> ValidateCustomerAccess(Guid userId)
    {
        var userRole = await _userRoleRepository.GetQueryable()
            .Include(ur => ur.Role)
            .FirstOrDefaultAsync(ur => ur.UserID == userId &&
                                       ur.Role.RoleName == "CUSTOMER");

        return userRole != null;
    }

    private async Task<bool> ValidateEmployeeAccess(Guid organizationId, List<Guid> employeeIds)
    {
        var employees = await _employeeRepository.GetQueryable()
            .Include(e => e.Company)
            .Where(e => employeeIds.Contains(e.Id))
            .ToListAsync();

        return employees.Count == employeeIds.Count &&
               employees.All(e => e.Company.OrganizationID == organizationId);
    }

    private Guid GetCurrentUserId()
    {
        var userIdClaim = _httpContextAccessor.HttpContext?.User.Claims
            .FirstOrDefault(c => c.Type == "userId");

        if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var userId))
        {
            throw new UnauthorizedAccessException("User not authenticated");
        }

        return userId;
    }

    protected override Expression<Func<EmployeeSchedule, bool>> BuildSearchTermFilter(string searchTerm)
    {
        return s => s.Employee.EmployeeName.ToLower().Contains(searchTerm) ||
                    s.Employee.EmployeeEmail.ToLower().Contains(searchTerm);
    }

    #endregion
}