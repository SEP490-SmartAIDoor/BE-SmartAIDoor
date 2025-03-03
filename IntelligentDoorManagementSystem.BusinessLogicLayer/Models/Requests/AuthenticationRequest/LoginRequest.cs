using DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Requests.AuthenticationRequest;

public record LoginRequest(
    string Email,
    string Password
)
{
    public LoginRequest() : this(default, default)
    {
    }
}