using BusinessLogicLayer.Models.Requests.UserRequest;
using BusinessLogicLayer.ServiceContracts;
using Microsoft.AspNetCore.Mvc;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.UserResponse;

namespace IntelligentDoorManagementSystem.API.ApiControllers;
[ApiController]
[Route("api/[controller]s")]
public class UserController : ControllerBase
{
    private readonly IUserService _userService;

    public UserController(IUserService userService)
    {
        _userService = userService;
    }
    
    [HttpGet]
    public async Task<IActionResult> GetUsers(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? sortBy = "PersonName",
        [FromQuery] string? sortDirection = "asc",
        [FromQuery] string searchTerm = "")
    {
        var users = await _userService.GetAllAsync(pageNumber, pageSize, sortBy, sortDirection, searchTerm);
        return Ok(users);
    }
    
    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        try
        {
            var user = await _userService.GetByIdAsync(id);
            if (user == null) 
                return NotFound();
            return Ok(BaseResponse<UserDetailResponse>.SuccessResult(user, "User retrieved successfully."));
        }
        catch (Exception e)
        {
            return Ok(BaseResponse<UserDetailResponse>.ErrorResult(e.Message, new List<string> { e.ToString() }));
        }
    }
    
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateUserRequest updateModel)
    {
        if (!ModelState.IsValid)
            return Ok(BaseResponse<bool>.ErrorResult("Invalid data", ModelState.Values.SelectMany(v => v.Errors.Select(e => e.ErrorMessage)).ToList()));
    
        try
        {
            var success = await _userService.UpdateAsync(id, updateModel);
            if (!success)
                return Ok(BaseResponse<bool>.ErrorResult("User not found!"));
    
            return Ok(BaseResponse<bool>.SuccessResult(true, "User updated successfully."));
        }
        catch (Exception ex)
        {
            return Ok(BaseResponse<bool>.ErrorResult(ex.Message, new List<string> { ex.ToString() }));
        }
    }
    
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        try
        {
            var success = await _userService.DeleteAsync(id);
            if (!success)
                return Ok(BaseResponse<bool>.ErrorResult("User not found!"));
    
            return Ok(BaseResponse<bool>.SuccessResult(true, "User deleted successfully."));
        }
        catch (Exception ex)
        {
            return Ok(BaseResponse<bool>.ErrorResult(ex.Message, new List<string> { ex.ToString() }));
        }
    }
    
    [HttpPut("role")]
    public async Task<IActionResult> DeleteUserRole([FromBody] DeleteUserRoleRequest request)
    {
        try
        {
            await _userService.DeleteUserRoleAsync(request);
            return Ok(new
            {
                success = true,
                message = "Xoá role thành công."
            });
        }
        catch (Exception ex)
        {
            return BadRequest(new
            {
                success = false,
                message = ex.Message
            });
        }
    }
}