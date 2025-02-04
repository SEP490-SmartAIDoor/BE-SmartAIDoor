using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

public class Gate : BaseEntity
{
    public string GateName { get; set; }
    public GateDirection Direction { get; set; }
    public double Price { get; set; }
    public GateStatus Status { get; set; }
    public PermissionLevel PermissionLevel { get; set; }
    public DateTime? LastMaintenanceDate { get; set; }
    public string Model { get; set; }
    public int TotalQuantity { get; set; }

    public virtual ICollection<AccessLog> AccessLogs { get; set; }
    public virtual ICollection<GateAssignment> GateAssignments { get; set; }
    public virtual ICollection<DeviceAssigment> DeviceAssigments { get; set; }
    public virtual ICollection<SupportTicket> SupportTickets { get; set; }
}