namespace SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

public class Device : BaseEntity
{
    public Guid GateID { get; set; }
    public string DeviceName { get; set; }
    public string SerialNumber { get; set; }
    public DateTime InstallDate { get; set; }
    public string Manufacturer { get; set; }
    public string Model { get; set; }
    
    public virtual Gate Gate { get; set; }
}