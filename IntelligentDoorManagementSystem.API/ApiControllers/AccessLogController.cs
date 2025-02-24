using BusinessLogicLayer.Models.Responses.AccessLogResponse;
using BusinessLogicLayer.ServiceContracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IntelligentDoorManagementSystem.API.ApiControllers;

[ApiController]
[Route("api/[controller]")]
//[Authorize(Roles = "CUSTOMER")]
public class AccessLogController : ControllerBase
{
    private readonly IAccessLogService _accessLogService;

    public AccessLogController(IAccessLogService accessLogService)
    {
        _accessLogService = accessLogService;
    }
    
    [HttpGet("gate")]
    public async Task<IActionResult> GetAccessLogs(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string sortBy = "",
        [FromQuery] string sortDirection = "asc",
        [FromQuery] string searchTerm = "",
        [FromQuery] Guid gateId = default)
    {
        try
        {
            var response = await _accessLogService.GetAccessLogsByGateId(gateId ,pageNumber, pageSize, sortBy,
                sortDirection, searchTerm);
            return Ok(response);
        }
        catch (Exception ex)
        {
            return BadRequest(BaseListResponse<AccessLogResponse>.ErrorResult(
                $"Error retrieving accesslogs: {ex.Message}",
                new List<string> { ex.ToString() }
            ));
        }
    }
    
    [HttpGet("{accessLogId}")]
    public async Task<IActionResult> GetAccessLogDetail(Guid accessLogId)
    {
        try
        {
            var response = await _accessLogService.GetAccessLogDetail(accessLogId);
            if (!response.Success)
            {
                return NotFound(response);
            }
            return Ok(response);
        }
        catch (Exception ex)
        {
            return BadRequest(BaseResponse<AccessLogResponse>.ErrorResult(
                $"Error retrieving access log detail: {ex.Message}",
                new List<string> { ex.ToString() }
            ));
        }
    }
}