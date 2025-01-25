using Google.Apis.Auth;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Requests.AuthRequest;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.Auth;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;

public interface IAuthService
{
    Task<GoogleJsonWebSignature.Payload> VerifyGoogleToken(ExternalAuthRequest externalAuth);
    Task<ExternalAuthResponse> HandleExternalLogin(ExternalAuthRequest externalAuth);
    Task<SeedRolesResponse> SeedRolesAsync();
    Task SetPasswordAsync(SetPasswordRequest request);
}