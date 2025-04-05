using BusinessLogicLayer.Models.Requests.UserRequest;
using BusinessLogicLayer.ServiceContracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Requests.AuthRequest;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.UserResponse;

namespace IntelligentDoorManagementSystem.API.ApiControllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UserController : ControllerBase
    {
        private readonly IUserService _userService;

        public UserController(IUserService userService)
        {
            _userService = userService;
        }

        [HttpGet]
        [Authorize(Roles = "ADMIN, MANAGER")]
        public async Task<IActionResult> GetUsers(
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string? sortBy = "PersonName",
            [FromQuery] string? sortDirection = "asc",
            [FromQuery] string searchTerm = "")
        {
            try
            {
                var response = await _userService.GetAllAsync(pageNumber, pageSize, sortBy, sortDirection, searchTerm);
                return Ok(response);
            }
            catch (Exception ex)
            {
                return BadRequest(BaseListResponse<UserResponse>.ErrorResult(
                    $"Error retrieving users: {ex.Message}", new List<string> { ex.ToString() }
                ));
            }
        }

        [HttpGet("{id}")]
        [Authorize(Roles = "ADMIN, MANAGER, CUSTOMER")]
        public async Task<IActionResult> GetById(Guid id)
        {
            try
            {
                var response = await _userService.GetByIdAsync(id);
                if (!response.Success)
                    return NotFound(response);
                return Ok(response);
            }
            catch (Exception ex)
            {
                return BadRequest(BaseResponse<UserDetailResponse>.ErrorResult(
                    ex.Message, new List<string> { ex.ToString() }
                ));
            }
        }

        [HttpPut("{id}")]
        [Authorize]
        public async Task<IActionResult> Update(Guid id, [FromBody] UpdateUserRequest updateModel)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(BaseResponse<bool>.ErrorResult(
                    "Invalid data",
                    ModelState.Values.SelectMany(v => v.Errors.Select(e => e.ErrorMessage)).ToList()
                ));
            }

            try
            {
                var response = await _userService.UpdateAsync(id, updateModel);
                if (!response.Success)
                    return NotFound(response);

                return Ok(response);
            }
            catch (Exception ex)
            {
                return BadRequest(BaseResponse<bool>.ErrorResult(
                    ex.Message, new List<string> { ex.ToString() }
                ));
            }
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "ADMIN")]
        public async Task<IActionResult> Delete(Guid id)
        {
            try
            {
                var response = await _userService.DeleteAsync(id);
                if (!response.Success)
                    return NotFound(response);

                return Ok(response);
            }
            catch (Exception ex)
            {
                return BadRequest(BaseResponse<bool>.ErrorResult(
                    ex.Message, new List<string> { ex.ToString() }
                ));
            }
        }
        [HttpPut("password")]
        [Authorize]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(BaseResponse<bool>.ErrorResult(
                    "Dữ liệu không hợp lệ",
                    ModelState.Values.SelectMany(v => v.Errors.Select(e => e.ErrorMessage)).ToList()
                ));
            }

            try
            {
                var response = await _userService.ChangePasswordAsync(request);
                if (!response.Success)
                    return BadRequest(response);
                return Ok(response);
            }
            catch (Exception ex)
            {
                return BadRequest(BaseResponse<bool>.ErrorResult(
                    ex.Message, new List<string> { ex.ToString() }
                ));
            }
        }

    }
}
