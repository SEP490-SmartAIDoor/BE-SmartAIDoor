namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.GateResponse;

public record GateDeviceAssignmentResponse(
    Guid DeviceId,
    string DeviceName,
    string DeviceModel,
    Guid? CompanyId,
    string CompanyName,
    Guid? OrganizationId,
    string OrganizationName,
    int AssignedQuantity,
    DateTime? StartDate,
    DateTime? EndDate)
{
    public GateDeviceAssignmentResponse() : this(default, default, default, default, default, default, default, default, default, default)
    {
    }
}