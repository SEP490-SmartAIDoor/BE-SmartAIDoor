namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.AuthenticationResponse;

public record SeedRolesResponse(
    bool IsSucceed,
    string? Token)
{
    public SeedRolesResponse() : this(default, default)
    {
    }
}