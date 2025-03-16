using BusinessLogicLayer.Models.Requests.AccessLogRequest;
using BusinessLogicLayer.Models.Responses.AccessLogResponse;
using BusinessLogicLayer.ServiceContracts;
using IntelligentDoorManagementSystem.API.SignalR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;

namespace IntelligentDoorManagementSystem.API.ApiControllers;

[ApiController]
[Route("api/[controller]")]

public class AccessLogController : ControllerBase
{
    private readonly IAccessLogService _accessLogService;
    private readonly IHubContext<AccessLogHub> _hubContext;

    public AccessLogController(IAccessLogService accessLogService, IHubContext<AccessLogHub> hubContext)
    {
        _accessLogService = accessLogService;
        _hubContext = hubContext;
    }
    [Authorize(Roles = "CUSTOMER")]
    [HttpGet("gate/{gateId}")]
    public async Task<IActionResult> GetAccessLogs(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string sortBy = "",
        [FromQuery] string sortDirection = "asc",
        [FromQuery] string searchTerm = "",
        [FromRoute] Guid gateId = default)
    {
        try
        {
            var response = await _accessLogService.GetAccessLogsByGateId(gateId, pageNumber, pageSize, sortBy,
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
    [Authorize(Roles = "CUSTOMER,EMPLOYEE")]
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
    [Authorize(Roles = "CUSTOMER")]
    [HttpPost]
    public async Task<IActionResult> CreateAccessLog([FromBody] AccessLogRequest request)
    {
        try
        {
            var response = await _accessLogService.CreateAccessLogAsync(request);
            if (response.Success)
            {
                await _hubContext.Clients.All.SendAsync("ReceiveAccessLog", response.Data);
            }
            return Ok(response);
        }
        catch (Exception ex)
        {
            return BadRequest(BaseResponse<AccessLogResponse>.ErrorResult(
                ex.Message,
                new List<string> { ex.ToString() }
            ));
        }
    }
    [Authorize(Roles = "CUSTOMER")]
    [HttpGet("company/{companyId}")]
    public async Task<IActionResult> GetAccessLogsByCompany(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string sortBy = "",
        [FromQuery] string sortDirection = "asc",
        [FromQuery] string searchTerm = "",
        [FromRoute] Guid companyId = default)
    {
        try
        {
            var response = await _accessLogService.GetAccessLogsByCompanyId(companyId, pageNumber, pageSize, sortBy,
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
    [Authorize(Roles = "EMPLOYEE")]
    [HttpGet("employee")]
    public async Task<IActionResult> GetEmployeeAccessLogs(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string sortBy = "",
        [FromQuery] string sortDirection = "asc",
        [FromQuery] string searchTerm = "")
    {
        try
        {
            var response = await _accessLogService.GetAccessLogsByEmployeeId(pageNumber, pageSize, sortBy,
                sortDirection, searchTerm);
            return Ok(response);
        }
        catch (Exception ex)
        {
            return BadRequest(BaseListResponse<AccessLogResponse>.ErrorResult(
                $"Error retrieving employee access logs: {ex.Message}",
                new List<string> { ex.ToString() }
            ));
        }
    }
}