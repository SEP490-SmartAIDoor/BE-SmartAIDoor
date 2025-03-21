using BusinessLogicLayer.Models.Requests.GateRequest;
using BusinessLogicLayer.ServiceContracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.GateResponse;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace IntelligentDoorManagementSystem.API.ApiControllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "CUSTOMER")]
public class GateController : BaseController<Gate, GateDetailResponse, CreateOrUpdateGateRequest>
{
    private readonly IGateService _gateService;

    public GateController(
        IGateService gateService,
        ILogger<BaseController<Gate, GateDetailResponse, CreateOrUpdateGateRequest>> logger) :
        base(gateService, logger)
    {
        _gateService = gateService;
    }
    
    [HttpGet("rooms")]
    [Authorize(Roles = "CUSTOMER")]
    public async Task<ActionResult<BaseResponse<List<GateRoomAssignmentResponse>>>> GetAllAssignedGatesWithRoomDetails(
        [FromQuery] string searchTerm = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _gateService.GetAllAssignedGatesWithRoomDetailsAsync(
                searchTerm,
                cancellationToken
            );
        
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi lấy danh sách cổng đã được phân công vào phòng");
            return StatusCode(500, BaseResponse<List<GateRoomAssignmentResponse>>.ErrorResult(
                "Lỗi hệ thống khi lấy danh sách cổng đã được phân công"));
        }
    }

    [HttpPost("assignment/room")]
    public async Task<ActionResult<BaseResponse<UnassignGateFromRoomResponse>>> UnassignGateFromRoom(
        [FromBody] UnassignGateFromRoomRequest request)
    {
        try
        {
            var response = await _gateService.UnassignGateFromRoomAsync(request);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error unassigning gate {GateId} from room {RoomId}",
                request.GateId, request.RoomId);
            return StatusCode(500, BaseResponse<UnassignGateFromRoomResponse>.ErrorResult("Internal server error"));
        }
    }

    [HttpPost]
    public override async Task<ActionResult<BaseResponse<GateDetailResponse>>> Create(
        [FromBody] CreateOrUpdateGateRequest request)
    {
        try
        {
            var response = await _service.CreateAsync(request);
            if (!response.Success)
                return BadRequest(response);

            return StatusCode(201, response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating gate");
            return StatusCode(500, BaseResponse<GateDetailResponse>.ErrorResult("Internal server error"));
        }
    }

    [HttpPut("{id}")]
    public override async Task<ActionResult<BaseResponse<GateDetailResponse>>> Update(
        Guid id,
        [FromBody] CreateOrUpdateGateRequest request)
    {
        try
        {
            var response = await _service.UpdateAsync(id, request);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating gate with ID {Id}", id);
            return StatusCode(500, BaseResponse<GateDetailResponse>.ErrorResult("Internal server error"));
        }
    }

    [HttpPost("{id}/batch")]
    public async Task<ActionResult<BaseResponse<GateDetailResponse>>> AssignDeviceBatchToGate(
        Guid id,
        [FromBody] List<AssignGateBatchRequest> batchRequest)
    {
        try
        {
            var response = await _gateService.AssignBatchToRoomAsync(id, batchRequest);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error assigning gate with ID {Id} to gate", id);
            return StatusCode(500, BaseResponse<GateDetailResponse>.ErrorResult("Internal server error"));
        }
    }

    [HttpGet("paged")]
    [Authorize]
    public override async Task<ActionResult<BaseListResponse<GateDetailResponse>>> GetPaged(
        [FromQuery] int pageIndex = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string searchTerm = "",
        [FromQuery] string orderBy = "",
        CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _service.GetPagedListAsync(
                searchTerm: searchTerm,
                orderBy: orderBy,
                pageIndex: pageIndex,
                pageSize: pageSize,
                cancellationToken: cancellationToken
            );

            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving paged gates");
            return StatusCode(500, BaseListResponse<GateDetailResponse>.ErrorResult("Internal server error"));
        }
    }

    [HttpGet("room/{roomId}")]
    public async Task<IActionResult> GetGates(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string sortBy = "",
        [FromQuery] string sortDirection = "asc",
        [FromQuery] string searchTerm = "",
        [FromRoute] Guid roomId = default)
    {
        try
        {
            var response = await _gateService.GetGatesByRoom(roomId, pageNumber, pageSize, sortBy,
                sortDirection, searchTerm);
            return Ok(response);
        }
        catch (Exception ex)
        {
            return BadRequest(BaseListResponse<GateDetailResponse>.ErrorResult(
                $"Error retrieving gates: {ex.Message}",
                new List<string> { ex.ToString() }
            ));
        }
    }
}