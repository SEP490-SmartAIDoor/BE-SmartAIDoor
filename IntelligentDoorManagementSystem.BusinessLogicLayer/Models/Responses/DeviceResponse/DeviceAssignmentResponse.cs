namespace BusinessLogicLayer.Models.Responses.DeviceResponse;

public record DeviceLocationInfoReponse(
    Guid GateID,
    string GateName,
    string RoomNumber,
    string Floor
);