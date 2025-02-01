namespace BusinessLogicLayer.Models.Responses.DeviceResponse;

public record DeviceAssignmentResponse(
    Guid GateID,
    string GateName,
    string RoomNumber,
    string Floor,
    string CompanyName,
    string OrganizationName,
    int AssignedQuantity,
    DateTime InstallDate
);