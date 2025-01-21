namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.AuthenticationResponse;

public class LoginResponse
{
    public bool IsSucceed { get; set; }
    public string? Token { get; set; }
    public DateTime Expiration { get; set; }
    public string RefreshToken { get; set; }
    public string Message { get; set; }
    public string? Role { get; set; }
    public Guid? UserId { get; set; }
    public string Email { get; set; }
}