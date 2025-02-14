namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.Auth;

public class ExternalAuthResponse
{
    public bool IsSucceed { get; set; }
    public string? Token { get; set; }
    public string? RefreshToken { get; set; }
    public string? Role { get; set; }
    public string? UserId { get; set; }
    public string? Email { get; set; }
    public string? ErrorMessage { get; set; }
    public Boolean? RequiresPasswordSetup { get; set; }
}
