using BusinessLogicLayer.Models.Responses.DeviceResponse;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.GateResponse;

public record GateDetailResponse(
    Guid GateID,
    string GateName,
    GateStatus GateStatus,
    string Model,
    DateTime? CreatedDate,
    int TotalQuantity,
    int TotalAssigned,
    Guid? CompanyID,
    string CompanyName,
    Guid? OrganizationID, 
    string OrganizationName,
    List<GateAssignmentResponse>? GateAssignments,
    List<DeviceAssignmentResponse>? GateDevices
)
{
    public GateDetailResponse() : this(default, default, default, default, default,
        default, default, default, default, default, default, default, default)
    {
    }
}