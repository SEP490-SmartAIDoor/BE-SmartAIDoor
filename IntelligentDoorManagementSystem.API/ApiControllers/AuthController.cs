using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Requests.AuthenticationRequest;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Requests.AuthRequest;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.Auth;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.AuthenticationResponse;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;
using LoginRequest =
    SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Requests.AuthenticationRequest.LoginRequest;
using RegisterRequest =
    SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Requests.AuthenticationRequest.RegisterRequest;

namespace IntelligentDoorManagementSystem.API.ApiControllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly IValidator<RegisterRequest> _registerValidator;

    public AuthController(
        IAuthService authService,
        IValidator<RegisterRequest> registerValidator
    )
    {
        _authService = authService;
        _registerValidator = registerValidator;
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
            return BadRequest(
                new ExternalAuthResponse
                {
                    IsSucceed = false,
                    ErrorMessage = result.ErrorMessage,
                    Token = null,
                    Email = null,
                    Role = null,
                    UserId = null
                }
            );

        return Ok(result);
    }

    [HttpPost("password")]
    [Authorize]
    public async Task<IActionResult> SetPassword([FromBody] SetPasswordRequest request)
    {
        try
        {
            await _authService.SetPasswordAsync(request);
            return Ok(new { message = "Password updated successfully." });
        }
        catch (Exception e)
        {
            return BadRequest(new { message = e.Message });
        }
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest model)
    {
        var validationResult = await _registerValidator.ValidateAsync(model);
        if (!validationResult.IsValid)
        {
            var errors = validationResult.Errors.Select(e => e.ErrorMessage).ToList();
            return BadRequest(BaseResponse<RegisterResponse>.ErrorResult("Yêu cầu không hợp lệ", errors));
        }

        var result = await _authService.RegisterAsync(model);
        if (!result.Success)
            return BadRequest(result);

        return Ok(result);
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest model)
    {
        try
        {
            var result = await _authService.LoginAsync(model);
            return Ok(result);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = "Username or password is incorrect" });
        }
    }

    [HttpPost("login/employee")]
    public async Task<IActionResult> LoginEmployee([FromBody] EmployeeLoginRequest request)
    {
        try
        {
            var result = await _authService.EmployeeLoginAsync(request);
            return Ok(result);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = "Email or code is incorrect" });
        }
    }

    [HttpPost("token")]
    public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenRequest refresh)
    {
        try
        {
            var response = await _authService.RefreshTokenAsync(refresh);
            return Ok(response);
        }
        catch (SecurityTokenException ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
    }

    [HttpPut("role")]
    public async Task<IActionResult> UpdateRole([FromBody] UpdateRoleRequest model)
    {
        try
        {
            var result = await _authService.UpdateUserRole(model);
            return Ok(result);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("otp")]
    public async Task<IActionResult> VerifyOtp([FromBody] VerifyOtpRequest model)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        try
        {
            var isValid = await _authService.VerifyOtpAsync(model.Email, model.Otp);
            if (!isValid)
                return BadRequest(new { message = "Invalid or expired OTP." });

            return Ok(
                new { message = "OTP verified successfully. Your account is now active." }
            );
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        try
        {
            var result = await _authService.ForgotPasswordAsync(request.Email);
            return Ok(result);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("forgot-password/otp")]
    public async Task<IActionResult> VerifyForgotPasswordOtp([FromBody] VerifyOtpRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        try
        {
            var result = await _authService.VerifyForgotPasswordOtpAsync(request);
            return Ok(result);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("forgot-password/reset")]
    public async Task<IActionResult> ResetPassword([FromBody] SetForgotPasswordRequest request)
    {
        try
        {
            await _authService.ResetPasswordAsync(request);
            return Ok(new { message = "Mật khẩu đã được cập nhật thành công." });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}