using BusinessLogicLayer.Models.Responses.DeviceResponse;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.CompanyResponse;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.DeviceResponse;

public record DeviceDetailResponse(
    Guid DeviceID,
    string DeviceName,
    string SerialNumber,
    DateTime? InstallDate,
    string Manufacturer,
    string Model,
    DeviceStatus Status,
    double Price,
    DateTime ManufactureDate,
    int InUse,
    DateTime? LastMaintenanceDate,
    DeviceLocationInfoReponse? LocationInfo,
    DeviceUserInfoResponse UserInfo)
{
    public DeviceDetailResponse() : this(default, default, default, default,
        default, default, default, default,
        default, default, default, default, default)
    {
    }
}