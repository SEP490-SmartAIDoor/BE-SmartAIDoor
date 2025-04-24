using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

public class Gate : BaseEntity
{
    public string GateName { get; set; }
    public GateStatus Status { get; set; }
    public string Model { get; set; }
    public string Description { get; set; }

    public virtual ICollection<AccessLog> AccessLogs { get; set; }
    public virtual ICollection<RoomGate> RoomGates { get; set; }
    public virtual ICollection<GateDevice> GateDevices { get; set; }
}