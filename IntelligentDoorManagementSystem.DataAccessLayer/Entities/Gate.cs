using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

public class Gate : BaseEntity
{
    public Guid RoomID { get; set; }
    public string GateName { get; set; }
    public GateDirection Direction { get; set; }
    public DateTime InstallDate { get; set; }
    public GateStatus Status { get; set; }
    public PermissionLevel PermissionLevel { get; set; }
    public int InUse { get; set; }
    
    public virtual Room Room { get; set; }
    public virtual ICollection<AccessLog> AccessLogs { get; set; }
    public virtual ICollection<DeviceAssigment> DeviceAssigments { get; set; }
    public virtual ICollection<SupportTicket> SupportTickets { get; set; }
}