using BusinessLogicLayer.Models.Responses.AuthenticationResponse;
using Google.Apis.Auth;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Requests.AuthenticationRequest;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Requests.AuthRequest;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.Auth;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.AuthenticationResponse;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces
{
    public interface IAuthService
    {
        Task<GoogleJsonWebSignature.Payload> VerifyGoogleToken(ExternalAuthRequest externalAuth);
        Task<ExternalAuthResponse> HandleExternalLogin(ExternalAuthRequest externalAuth);
        Task<SeedRolesResponse> SeedRolesAsync();
        Task SetPasswordAsync(SetPasswordRequest request);
        Task<BaseResponse<RegisterResponse>> RegisterAsync(RegisterRequest model);
        Task<LoginResponse> LoginAsync(LoginRequest model);
        Task<EmployeeLoginResponse> EmployeeLoginAsync(EmployeeLoginRequest request);
        Task<UpdateRoleResponse> UpdateUserRole(UpdateRoleRequest request);
        Task<LoginResponse> RefreshTokenAsync(RefreshTokenRequest refresh);
        Task<bool> VerifyOtpAsync(string email, string otp);
        Task<ForgotPasswordResponse> ForgotPasswordAsync(string email);
        Task<VerifyOtpResponse> VerifyForgotPasswordOtpAsync(VerifyOtpRequest request);
        Task ResetPasswordAsync(SetForgotPasswordRequest request);
    }
}