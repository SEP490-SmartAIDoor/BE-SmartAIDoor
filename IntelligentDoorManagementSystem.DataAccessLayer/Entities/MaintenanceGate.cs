using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

public class MaintenanceGate : BaseEntity
{
    public Guid GateID { get; set; }
    public string Description { get; set; }
    public MaintenanceStatus Status { get; set; }
    
    public virtual Gate Gate { get; set; }
}