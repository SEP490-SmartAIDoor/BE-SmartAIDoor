namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.Auth;

public record SeedRolesResponse(
    bool IsSucceed,
    string? Token)
{
    public SeedRolesResponse() : this(default, default)
    {
    }
}