namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Requests.AuthenticationRequest;

public class RegisterRequest
{
    public string PersonName { get; set; }
    public string Email { get; set; }
    public string PasswordHash  { get; set; }
}