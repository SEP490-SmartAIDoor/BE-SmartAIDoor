using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.GateResponse;

public record GateDetailResponse(
    Guid GateID,
    string GateName,
    GateStatus GateStatus,
    double Price,
    string Model,
    DateTime? LastMaintenanceDate,
    int TotalQuantity,
    int TotalAssigned,
    List<GateAssignmentResponse>? GateAssignments
)
{
    public GateDetailResponse() : this(default, default, default, default, default
        , default, default, default, default)
    {
    }
}