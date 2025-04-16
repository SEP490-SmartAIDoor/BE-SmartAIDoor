using BusinessLogicLayer.Models.Responses.DeviceResponse;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.DeviceResponse;

public record DeviceDetailResponse(
    Guid DeviceID,
    string DeviceName,
    string SerialNumber,
    string Code,
    string Manufacturer,
    string Model,
    DateTime? CreatedDate,
    DeviceStatus Status,
    DateTime ManufactureDate,
    List<DeviceAssignmentResponse>? DeviceAssignments, 
    CustomerInfoResponse CustomerInfo,
    List<InstallationInfo> InstallationDates
)
{
    public DeviceDetailResponse() : this(
        default, default, default, default, default, default
        , default, default, default, default, default, default)
    {
    }
}