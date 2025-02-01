namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.AuthenticationResponse;

public class AuthResponse
{
    public string Token { get; set; }
    public DateTime Expiration { get; set; }
    public string Message { get; set; }
    public string Email { get; set; }
}
