using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

public class GateAssignment : BaseEntity
{
    public Guid GateID { get; set; }
    public Guid RoomID { get; set; }
    public int AssignedQuantity { get; set; }
    public DateTime InstallDate { get; set; }
    public PermissionLevel AssignedPermissionLevel { get; set; }
    public GateDirection AssignedGateDirection { get; set; }
    public string? InstalledBy { get; set; }

    public virtual Gate Gate { get; set; }
    public virtual Room Room { get; set; }
}