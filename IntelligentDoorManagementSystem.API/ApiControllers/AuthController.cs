using Microsoft.AspNetCore.Mvc;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Requests.AuthRequest;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.Auth;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;

namespace IntelligentDoorManagementSystem.API.ApiControllers;

[Route("api/auth")]
[ApiController]
public class AuthController : Controller
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("roles")]
    public async Task<IActionResult> SeedRoles()
    {
        var seedRoles = await _authService.SeedRolesAsync();
        return Ok(seedRoles);
    }

    [HttpPost("google")]
    public async Task<IActionResult> LoginGoogle([FromBody] ExternalAuthRequest request)
    {
        var result = await _authService.HandleExternalLogin(request);
        if (!result.IsSucceed)
        {
            return BadRequest(new ExternalAuthResponse
            {
                IsSucceed = false,
                ErrorMessage = result.ErrorMessage,
                Token = null,
                Email = null,
                Role = null,
                UserId = null,
            });
        }

        return Ok(result);
    }

    [HttpPost]
    [Route("set-password")]
    public async Task<IActionResult> SetPassword([FromBody] SetPasswordRequest request)
    {
        try
        {
            await _authService.SetPasswordAsync(request);
            return Ok(new 
            {
                message = "Password updated successfully."
            });
        }
        catch (Exception e)
        {
            return BadRequest(new { message = e.Message });
        }
    }
}