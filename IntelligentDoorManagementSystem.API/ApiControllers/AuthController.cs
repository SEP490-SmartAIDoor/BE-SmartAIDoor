using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Requests.AuthRequest;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Requests.AuthenticationRequest;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Requests.VerifyOtpRequest;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.Auth;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;

namespace IntelligentDoorManagementSystem.API.ApiControllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        // =========================
        // 1) SEED ROLES
        // =========================
        [HttpPost("roles")]
        public async Task<IActionResult> SeedRoles()
        {
            var seedRoles = await _authService.SeedRolesAsync();
            return Ok(seedRoles);
        }

        // =========================
        // 2) LOGIN GOOGLE
        // =========================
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

        // =========================
        // 3) SET PASSWORD
        // =========================
        [HttpPost("set-password")]
        [Authorize]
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

        // =========================
        // 4) REGISTER
        // =========================
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterRequest model)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                var result = await _authService.RegisterAsync(model);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // =========================
        // 5) LOGIN (Username/Password)
        // =========================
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

        // =========================
        // 6) REFRESH TOKEN
        // =========================
        [HttpPost("token")]
        [Authorize]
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

        // =========================
        // 7) UPDATE ROLE
        // =========================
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

        // =========================
        // 8) VERIFY OTP
        // =========================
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

                return Ok(new { message = "OTP verified successfully. Your account is now active." });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
    }
}
