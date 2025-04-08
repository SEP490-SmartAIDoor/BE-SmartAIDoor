namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Requests.AuthRequest;

public class SetPasswordRequest
{
    public string Email { get; set; }
    public string NewPassword { get; set; }
    public string? PhoneNumber { get; set; }
}
