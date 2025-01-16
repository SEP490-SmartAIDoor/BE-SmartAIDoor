using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

public class AccessLog : BaseEntity
{
    public Guid GateID { get; set; }
    public Guid EmployeeFaceID { get; set; }
    public Guid? EmployeeID { get; set; }
    public Guid? TimeSlotID { get; set; }
    public bool AccessGranted { get; set; }
    public AccessType AccessType { get; set; }
    public DateTime Timestamp { get; set; }
    
    public virtual EmployeeFace EmployeeFace { get; set; }
    public virtual Gate Gate { get; set; }
    public virtual Employee Employee { get; set; }
    public virtual TimeSlot TimeSlot { get; set; }
}