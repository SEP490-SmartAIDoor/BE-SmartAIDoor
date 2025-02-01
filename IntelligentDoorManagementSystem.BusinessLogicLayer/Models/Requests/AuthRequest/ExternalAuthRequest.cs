namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Requests.AuthRequest;

public class ExternalAuthRequest
{
    public string? Provider { get; set; } = "Google";
    public string? IdToken { get; set; }
}
