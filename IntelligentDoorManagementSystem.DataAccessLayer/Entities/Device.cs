using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

public class Device : BaseEntity
{
    public string DeviceName { get; set; }
    public string SerialNumber { get; set; }
    public DateTime ManufactureDate { get; set; }
    public string Manufacturer { get; set; }
    public DateTime? LastMaintenanceDate { get; set; }
    public DeviceStatus Status { get; set; }
    public string Model { get; set; }
    public double Price { get; set; }
    public int TotalQuantity { get; set; } 
    
    public virtual ICollection<DeviceAssigment> DeviceAssigments { get; set; }
}