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

    public async Task<BaseResponse<List<EmployeeScheduleResponse>>> CreateBatchAsync(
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

            var schedules = new List<EmployeeSchedule>();
            foreach (var employeeId in request.EmployeeIds)
            {
                var schedule = new EmployeeSchedule
                {
                    Id = Guid.NewGuid(),
                    EmployeeID = employeeId,
                    Timestamp = request.Timestamp,
                    WorkingHours = request.WorkingHours,
                    ScheduleType = request.ScheduleType,
                    Code = GenerateCode(typeof(EmployeeSchedule).Name.ToUpper()),
                    CreatedDate = GetLocalTime(),
                    TimeSlots = request.TimeSlots.Select(ts => new TimeSlot
                    {
                        Id = Guid.NewGuid(),
                        LocationID = ts.LocationID,
                        DayOfWeek = ts.DayOfWeek,
                        Code = GenerateCode(typeof(TimeSlot).Name.ToUpper()),
                        CreatedDate = GetLocalTime()
                    }).ToList()
                };
                schedules.Add(schedule);
            }

            await _repository.AddRangeAsync(schedules);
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
            _logger.LogError(ex, "Error in creating batch schedules");
            return BaseResponse<List<EmployeeScheduleResponse>>.ErrorResult("Error creating batch schedules");
        }
    }

    public async Task<BaseResponse<List<EmployeeScheduleResponse>>> UpdateBatchAsync(
        Guid scheduleId,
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

            var schedules = new List<EmployeeSchedule>();

            // Get and update existing schedule
            var existingSchedule = await _repository.GetQueryable()
                .Include(s => s.TimeSlots)
                .FirstOrDefaultAsync(s => s.Id == scheduleId);

            if (existingSchedule == null)
            {
                return BaseResponse<List<EmployeeScheduleResponse>>.ErrorResult("Schedule not found");
            }

            // Update existing schedule
            existingSchedule.Timestamp = request.Timestamp;
            existingSchedule.WorkingHours = request.WorkingHours;
            existingSchedule.ScheduleType = request.ScheduleType;
            existingSchedule.LastUpdatedDate = GetLocalTime();

            // Update time slots
            UpdateTimeSlots(existingSchedule, request.TimeSlots);
            await _repository.UpdateAsync(existingSchedule);
            schedules.Add(existingSchedule);

            // Create schedules for new employees
            var newEmployeeIds = request.EmployeeIds
                .Where(id => id != existingSchedule.EmployeeID)
                .ToList();

            if (newEmployeeIds.Any())
            {
                foreach (var employeeId in newEmployeeIds)
                {
                    var newSchedule = new EmployeeSchedule
                    {
                        Id = Guid.NewGuid(),
                        EmployeeID = employeeId,
                        Timestamp = request.Timestamp,
                        WorkingHours = request.WorkingHours,
                        ScheduleType = request.ScheduleType,
                        Code = GenerateCode(typeof(EmployeeSchedule).Name.ToUpper()),
                        CreatedDate = GetLocalTime(),
                        TimeSlots = request.TimeSlots.Select(ts => new TimeSlot
                        {
                            Id = Guid.NewGuid(),
                            LocationID = ts.LocationID,
                            DayOfWeek = ts.DayOfWeek,
                            Code = GenerateCode(typeof(TimeSlot).Name.ToUpper()),
                            CreatedDate = GetLocalTime()
                        }).ToList()
                    };
                    schedules.Add(newSchedule);
                }

                await _repository.AddRangeAsync(schedules.Where(s => s.Id != existingSchedule.Id));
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
            _logger.LogError(ex, "Error in updating batch schedules");
            return BaseResponse<List<EmployeeScheduleResponse>>.ErrorResult("Error updating batch schedules");
        }
    }

    #region Helper Method

    private async Task<Organization> GetUserOrganization(Guid userId)
    {
        return await _organizationRepository.GetQueryable()
            .FirstOrDefaultAsync(o => o.UserID == userId && !o.IsDeleted);
    }

    private void UpdateTimeSlots(EmployeeSchedule schedule, List<CreateTimeSlotLocationRequest> timeSlots)
    {
        foreach (var timeSlot in timeSlots)
        {
            var existingSlot = schedule.TimeSlots
                .FirstOrDefault(ts => ts.Id == timeSlot.Id);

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
                    Code = GenerateCode(typeof(TimeSlot).Name.ToUpper()),
                    CreatedDate = GetLocalTime()
                });
            }
        }

        var slotsToRemove = schedule.TimeSlots
            .Where(ts => !timeSlots.Any(t => t.Id == ts.Id))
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