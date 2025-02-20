using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

public class Gate : BaseEntity
{
    public string GateName { get; set; }
    public double Price { get; set; }
    public GateStatus Status { get; set; }
    public DateTime? LastMaintenanceDate { get; set; }
    public string Model { get; set; }
    public int TotalQuantity { get; set; }

    public virtual ICollection<AccessLog> AccessLogs { get; set; }
    public virtual ICollection<GateAssignment> GateAssignments { get; set; }
    public virtual ICollection<DeviceAssignment> DeviceAssignments { get; set; }
    public virtual ICollection<SupportTicket> SupportTickets { get; set; }
}