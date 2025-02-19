using BusinessLogicLayer.ServiceContracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.RoomResponse;

namespace IntelligentDoorManagementSystem.API.ApiControllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "CUSTOMER")]
public class RoomController : ControllerBase
{
    private readonly IRoomService _roomService;

    public RoomController(IRoomService roomService)
    {
        _roomService = roomService;
    }
    
    [HttpGet("company")]
    public async Task<IActionResult> GetRooms(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string sortBy = "",
        [FromQuery] string sortDirection = "asc",
        [FromQuery] string searchTerm = "",
        [FromQuery] Guid companyId = default)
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
                $"Error retrieving employees: {ex.Message}",
                new List<string> { ex.ToString() }
            ));
        }
    }
}