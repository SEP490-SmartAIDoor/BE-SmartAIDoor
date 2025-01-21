using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Requests.AuthenticationRequest;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.AuthenticationResponse;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;

public interface IAuthService
{
    Task<RegisterResponse> RegisterAsync(RegisterRequest model);
    Task<LoginResponse> LoginAsync(LoginRequest model);
    Task<UpdateRoleResponse> UpdateUserRole(UpdateRoleRequest request);
    Task<SeedRolesResponse> SeedRolesAsync();
    Task<LoginResponse> RefreshTokenAsync(RefreshTokenRequest refresh);
    Task<bool> VerifyOtpAsync(string email, string otp);
}