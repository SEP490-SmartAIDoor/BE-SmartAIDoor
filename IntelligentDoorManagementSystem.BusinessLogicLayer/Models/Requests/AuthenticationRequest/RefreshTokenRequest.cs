namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Requests.AuthenticationRequest;

public record RefreshTokenRequest(
    string AccessToken,
    string RefreshToken)
{
    public RefreshTokenRequest() : this(default, default)
    {
    }
}