namespace BusinessLogicLayer.Models.Responses.DeviceResponse;

public record DeviceAssignmentResponse(
    Guid DeviceId,
    string DeviceName,
    string Model,
    string RoomNumber,
    string Floor,
    Guid? CompanyId,
    string CompanyName,
    Guid? OrganizationId,
    string OrganizationName,
    int AssignedQuantity,
    DateTime? StartDate,
    DateTime? EndDate)
{
    public DeviceAssignmentResponse() : this(default, default, default, default, default
        , default, default, default, default, default, default, default)
    {
    }
}