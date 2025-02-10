using BusinessLogicLayer.Models.Requests;
using BusinessLogicLayer.ServiceContracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.EmployeeScheduleResponse;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace IntelligentDoorManagementSystem.API.ApiControllers;

[Route("api/[controller]")]
[ApiController]
[Authorize(Roles = "CUSTOMER")]
public class EmployeeScheduleController : BaseController<EmployeeSchedule, EmployeeScheduleResponse,
    CreateOrUpdateEmployeeScheduleRequest>
{
    private readonly IEmployeeScheduleService _employeeScheduleService;

    public EmployeeScheduleController(
        IEmployeeScheduleService employeeScheduleService,
        ILogger<BaseController<EmployeeSchedule, EmployeeScheduleResponse,
            CreateOrUpdateEmployeeScheduleRequest>> logger) :
        base(employeeScheduleService, logger)
    {
        _employeeScheduleService = employeeScheduleService;
    }

    [HttpPost("batch")]
    public async Task<IActionResult> CreateBatch([FromBody] CreateOrUpdateEmployeeScheduleRequest request)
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

    [HttpPut("batch/{id}")]
    public async Task<IActionResult> UpdateBatch(Guid id, [FromBody] CreateOrUpdateEmployeeScheduleRequest request)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var result = await _employeeScheduleService.UpdateBatchAsync(id, request);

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
            _logger.LogError(ex, "Error updating batch schedules for scheduleId: {id}", id);
            return StatusCode(StatusCodes.Status500InternalServerError,
                BaseResponse<List<EmployeeScheduleResponse>>.ErrorResult("Internal server error"));
        }
    }
}