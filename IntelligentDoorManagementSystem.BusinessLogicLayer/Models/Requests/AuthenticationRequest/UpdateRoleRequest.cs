namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Requests.AuthenticationRequest;

public record UpdateRoleRequest(
    Guid UserID,
    string RoleName)
{
    public UpdateRoleRequest() : this(default, default)
    {
    }
}