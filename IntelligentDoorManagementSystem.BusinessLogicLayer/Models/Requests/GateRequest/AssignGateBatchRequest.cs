using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace BusinessLogicLayer.Models.Requests.GateRequest;

public class AssignGateBatchRequest : BaseRequest
{
    public Guid RoomID { get; set; }
    public int Quantity { get; set; }
    public GateDirection Direction { get; set; }
    public PermissionLevel PermissionLevel { get; set; } = PermissionLevel.BASIC;
    public DateTime InstallDate { get; set; }
}