namespace SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

public class DeviceAssignment : BaseEntity
{
    public Guid DeviceID { get; set; }
    public Guid GateID { get; set; }
    public int AssignedQuantity { get; set; }
    public DateTime InstallDate { get; set; }
    public string? InstalledBy { get; set; }

    public virtual Device Device { get; set; }
    public virtual Gate Gate { get; set; }
}