namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.GateResponse;

public record GateAssignmentResponse(
    Guid RoomID,
    string RoomNumber,
    string Floor,
    string LocationName,
    string CompanyName,
    string OrganizationName,
    DateTime InstallDate,
    int AssignedQuantity
)
{
    public GateAssignmentResponse() : this(default, default, default, default,
        default, default, default, default)
    {
    }
}