namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Requests.AuthenticationRequest;

public class LoginRequest
{
    public string Email { get; set; }
    public string PasswordHash { get; set; }
}