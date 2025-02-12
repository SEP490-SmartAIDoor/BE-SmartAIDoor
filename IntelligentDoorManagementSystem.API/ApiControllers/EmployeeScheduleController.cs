using BusinessLogicLayer.Models.Requests;
using BusinessLogicLayer.ServiceContracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.EmployeeScheduleResponse;

namespace IntelligentDoorManagementSystem.API.ApiControllers;

[Route("api/[controller]")]
[ApiController]
[Authorize(Roles = "CUSTOMER")]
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

    [HttpPost("batch")]
    public async Task<IActionResult> CreateBatch([FromBody] List<CreateOrUpdateEmployeeScheduleRequest> request)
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
    public async Task<IActionResult> Update(Guid id, [FromBody] CreateOrUpdateEmployeeScheduleRequest request)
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
}