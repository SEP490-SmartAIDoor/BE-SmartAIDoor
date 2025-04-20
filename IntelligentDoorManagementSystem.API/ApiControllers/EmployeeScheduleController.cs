using BusinessLogicLayer.Models.Requests;
using BusinessLogicLayer.Models.Requests.EmployeeScheduleRequest;
using BusinessLogicLayer.ServiceContracts;
using DataAccessLayer.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.EmployeeScheduleResponse;

namespace IntelligentDoorManagementSystem.API.ApiControllers;

[Route("api/[controller]")]
[ApiController]
public class EmployeeScheduleController : ControllerBase
{
    private readonly IEmployeeScheduleService _employeeScheduleService;
    private ILogger<EmployeeScheduleController> _logger;

    public EmployeeScheduleController(
        IEmployeeScheduleService employeeScheduleService,
        ILogger<EmployeeScheduleController> logger)
    {
        _logger = logger;
        _employeeScheduleService = employeeScheduleService;
    }

    [HttpGet("{companyId}/company")]
    [Authorize(Roles = "CUSTOMER")]
    public async Task<IActionResult> GetEmployeeSchedulesWithFilter(
        Guid companyId,
        [FromQuery(Name = "approval-status")] ApprovalStatus? approvalStatus = null,
        [FromQuery(Name = "page-number")] int pageNumber = 1,
        [FromQuery(Name = "page-size")] int pageSize = 10,
        [FromQuery(Name = "sort-by")] string sortBy = "Timestamp",
        [FromQuery(Name = "sort-direction")] string sortDirection = "asc")
    {
        try
        {
            var result = await _employeeScheduleService.GetEmployeeSchedulesWithPagingAsync(
                approvalStatus,
                pageNumber,
                pageSize,
                sortBy,
                sortDirection,
                companyId);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting employee schedules with filter");
            return StatusCode(StatusCodes.Status500InternalServerError,
                BaseListResponse<EmployeeScheduleResponse>.ErrorResult("Internal server error"));
        }
    }

    [HttpGet]
    [Authorize(Roles = "EMPLOYEE")]
    public async Task<IActionResult> GetEmployeeSchedules([FromQuery] DateTime? startDate,
        [FromQuery] DateTime? endDate, [FromQuery(Name = "approval-status")] ApprovalStatus? approvalStatus = ApprovalStatus.NONE)
    {
        try
        {
            if (!startDate.HasValue)
            {
                var today = DateTime.Today;
                startDate = new DateTime(today.Year, today.Month, 1);
            }

            if (!endDate.HasValue)
            {
                endDate = startDate.Value.AddMonths(1).AddDays(-1);
            }

            var result = await _employeeScheduleService.GetEmployeeSchedulesAsync(startDate.Value, endDate.Value, approvalStatus);
            if (!result.Success)
            {
                return BadRequest(result);
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting employee schedules");
            return StatusCode(StatusCodes.Status500InternalServerError,
                BaseResponse<List<EmployeeScheduleResponse>>.ErrorResult("Internal server error"));
        }
    }

    [HttpGet("{id}")]
    [Authorize(Roles = "EMPLOYEE")]
    public async Task<IActionResult> EmployeeGetById(Guid id)
    {
        try
        {
            var result = await _employeeScheduleService.EmployeeGetByIdAsync(id);
            if (!result.Success)
            {
                if (result.Message.Contains("not found", StringComparison.OrdinalIgnoreCase))
                {
                    return NotFound(result);
                }

                return BadRequest(result);
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting schedule for employee: {id}", id);
            return StatusCode(StatusCodes.Status500InternalServerError,
                BaseResponse<EmployeeScheduleResponse>.ErrorResult("Internal server error"));
        }
    }

    [HttpGet("{id}/customer")]
    [Authorize(Roles = "CUSTOMER")]
    public async Task<IActionResult> CustomerGetById(Guid id, [FromQuery(Name = "approval-status")] ApprovalStatus? approvalStatus = ApprovalStatus.NONE)
    {
        try
        {
            var result = await _employeeScheduleService.CustomerGetByIdAsync(id, approvalStatus);
            if (!result.Success)
            {
                if (result.Message.Contains("not found", StringComparison.OrdinalIgnoreCase))
                {
                    return NotFound(result);
                }

                return BadRequest(result);
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting schedule: {id}", id);
            return StatusCode(StatusCodes.Status500InternalServerError,
                BaseResponse<EmployeeScheduleResponse>.ErrorResult("Internal server error"));
        }
    }

    [HttpPost("batch")]
    [Authorize(Roles = "CUSTOMER")]
    public async Task<IActionResult> CreateBatch([FromBody] List<CreateEmployeeScheduleRequest> request)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var result = await _employeeScheduleService.CreateBatchAsync(request);
            if (!result.Success)
            {
                return BadRequest(result);
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating batch schedules");
            return StatusCode(StatusCodes.Status500InternalServerError,
                BaseResponse<List<EmployeeScheduleResponse>>.ErrorResult("Internal server error"));
        }
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "CUSTOMER")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateEmployeeScheduleRequest request)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var result = await _employeeScheduleService.UpdateAsync(id, request);

            if (!result.Success)
            {
                if (result.Message.Contains("not found", StringComparison.OrdinalIgnoreCase))
                {
                    return NotFound(result);
                }

                return BadRequest(result);
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating schedules for scheduleId: {id}", id);
            return StatusCode(StatusCodes.Status500InternalServerError,
                BaseResponse<List<EmployeeScheduleResponse>>.ErrorResult("Internal server error"));
        }
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "CUSTOMER")]
    public async Task<ActionResult<BaseResponse<bool>>> Delete(Guid id)
    {
        try
        {
            var response = await _employeeScheduleService.DeleteAsync(id);
            if (!response.Success)
                return NotFound(response);

            return Ok(response);
        }
        catch (Exception ex)
        {
            return StatusCode(500, BaseResponse<bool>.ErrorResult("Internal server error"));
        }
    }

    [HttpPost("overtime-requests")]
    [Authorize(Roles = "EMPLOYEE")]
    public async Task<IActionResult> CreateOvertimeRequest([FromBody] CreateOvertimeRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var result = await _employeeScheduleService.CreateOvertimeRequestAsync(request);

        return Ok(result);
    }

    [HttpPut("overtime/{scheduleId}/approval")]
    [Authorize(Roles = "CUSTOMER")]
    public async Task<IActionResult> ApproveOvertime(Guid scheduleId, [FromQuery(Name = "is-approved")] bool isApproved, [FromQuery(Name = "reason")] string? reason)
    {
        var result = await _employeeScheduleService.ApproveOrRejectOvertimeAsync(scheduleId, isApproved, reason);
        if (!result.Success)
            return BadRequest(result);

        return Ok(result);
    }
}