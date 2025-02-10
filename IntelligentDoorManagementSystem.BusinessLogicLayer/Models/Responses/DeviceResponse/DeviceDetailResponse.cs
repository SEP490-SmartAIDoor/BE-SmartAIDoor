using BusinessLogicLayer.Models.Responses.DeviceResponse;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.DeviceResponse;

public record DeviceDetailResponse(
    Guid DeviceID,
    string DeviceName,
    string SerialNumber,
    string Manufacturer,
    string Model,
    DeviceStatus Status,
    double Price,
    DateTime ManufactureDate,
    DateTime? LastMaintenanceDate,
    int TotalQuantity,
    int TotalAssigned,
    List<DeviceAssignmentResponse>? DeviceAssignments
)
{
    public DeviceDetailResponse() : this(
        default, default, default, default, default, default
        , default, default, default, default, default, default)
    {
    }
}