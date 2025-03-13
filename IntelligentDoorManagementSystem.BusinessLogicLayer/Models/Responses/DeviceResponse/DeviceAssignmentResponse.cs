namespace BusinessLogicLayer.Models.Responses.DeviceResponse;

public record DeviceAssignmentResponse(
    Guid GateID,
    string GateName,
    string RoomNumber,
    string Floor,
    string CompanyName,
    string OrganizationName,
    int AssignedQuantity,
    DateTime? StartDate,
    DateTime? EndDate)
{
    public DeviceAssignmentResponse() : this(default, default, default, default
        , default, default, default, default, default)
    {
    }
}