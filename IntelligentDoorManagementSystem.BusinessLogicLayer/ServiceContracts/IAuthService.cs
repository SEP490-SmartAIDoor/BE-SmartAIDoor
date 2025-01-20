using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Requests.AuthenticationRequest;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.AuthenticationResponse;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest model);
    Task<AuthResponse> LoginAsync(LoginRequest model);
    Task<UpdateRoleResponse> UpdateUserRole(UpdateRoleRequest request);
    Task<AuthResponse> SeedRolesAsync();
}