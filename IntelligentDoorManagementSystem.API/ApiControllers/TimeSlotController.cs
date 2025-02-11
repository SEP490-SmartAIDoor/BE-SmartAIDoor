using BusinessLogicLayer.Models.Requests.TimeSlotRequest;
using BusinessLogicLayer.ServiceContracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.TimeSlotResponse;

namespace IntelligentDoorManagementSystem.API.ApiControllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "CUSTOMER")]
public class TimeSlotController : ControllerBase
{
    private readonly ITimeSlotService _timeSlotService;
    private readonly ILogger<TimeSlotController> _logger;

    public TimeSlotController(
        ITimeSlotService timeSlotService,
        ILogger<TimeSlotController> logger)
    {
        _logger = logger;
        _timeSlotService = timeSlotService;
    }

    [HttpPost("batch")]
    public async Task<IActionResult> CreateBatch([FromBody] List<CreateTimeSlotLocationRequest> requests)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var result = await _timeSlotService.CreateBatchAsync(requests);
            if (!result.Success)
            {
                return BadRequest(result);
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating time slots");
            return StatusCode(StatusCodes.Status500InternalServerError,
                BaseResponse<List<TimeSlotLocationResponse>>.ErrorResult("Internal server error"));
        }
    }

    [HttpPut("{id}")]
    public async Task<ActionResult<BaseResponse<TimeSlotLocationResponse>>> Update(
        Guid id,
        [FromBody] UpdateTimeSlotLocationRequest request)
    {
        try
        {
            var response = await _timeSlotService.UpdateAsync(id, request);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating device with ID {Id}", id);
            return StatusCode(500, BaseResponse<TimeSlotLocationResponse>.ErrorResult("Internal server error"));
        }
    }
}