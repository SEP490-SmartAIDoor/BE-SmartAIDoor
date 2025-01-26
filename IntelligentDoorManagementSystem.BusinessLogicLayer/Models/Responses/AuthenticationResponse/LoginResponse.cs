namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.AuthenticationResponse;

public record LoginResponse(
    bool? IsSucceed,
    string? Token,
    DateTime? Expiration,
    string? RefreshToken,
    string? Message,
    string? Role,
    Guid? UserId,
    string Email)
{
    public LoginResponse() : this(default, default, default, default, default,
        default, default, default)
    {
    }
}