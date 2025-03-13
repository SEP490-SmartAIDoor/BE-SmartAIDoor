using BusinessLogicLayer.Models.Requests;
using BusinessLogicLayer.ServiceContracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.RoomResponse;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace IntelligentDoorManagementSystem.API.ApiControllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "CUSTOMER")]
public class RoomController : BaseController<Room, RoomResponse, RoomRequest, IRoomService>
{
    private readonly IRoomService _roomService;

    public RoomController(IRoomService roomService, ILogger<BaseController<Room, RoomResponse, RoomRequest, IRoomService>> logger) : base(roomService, logger)
    {
        _roomService = roomService;
    }

    [HttpGet("company/{companyId}")]
    public async Task<IActionResult> GetRooms(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string sortBy = "",
        [FromQuery] string sortDirection = "asc",
        [FromQuery] string searchTerm = "",
        [FromRoute] Guid companyId = default)
    {
        try
        {
            var response = await _roomService.GetListRoom(pageNumber, pageSize, sortBy,
                sortDirection, searchTerm, companyId);
            return Ok(response);
        }
        catch (Exception ex)
        {
            return BadRequest(BaseListResponse<RoomResponse>.ErrorResult(
                $"Error retrieving rooms: {ex.Message}",
                new List<string> { ex.ToString() }
            ));
        }
    }

    [HttpPost]
    public override async Task<ActionResult<BaseResponse<RoomResponse>>> Create(
        [FromBody] RoomRequest request)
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
            _logger.LogError(ex, "Error creating room");
            return StatusCode(500, BaseResponse<RoomResponse>.ErrorResult("Internal server error"));
        }
    }

    [HttpPut("{id}")]
    public override async Task<ActionResult<BaseResponse<RoomResponse>>> Update(
        Guid id,
        [FromBody] RoomRequest request)
    {
        try
        {
            var response = await _roomService.UpdateAsync(id, request);
            if (!response.Success)
                return BadRequest(response);

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating room with ID {Id}", id);
            return StatusCode(500, BaseResponse<RoomResponse>.ErrorResult("Internal server error"));
        }
    }
}