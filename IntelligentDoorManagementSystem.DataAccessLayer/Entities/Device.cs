using DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

public class Device : BaseEntity
{
    public Guid UserID { get; set; }
    public Guid? CompanyID { get; set; }
    public string DeviceName { get; set; }
    public string SerialNumber { get; set; }
    public DateTime ManufactureDate { get; set; }
    public string Manufacturer { get; set; }
    public DeviceStatus Status { get; set; }
    public string Model { get; set; }
    public int TotalQuantity { get; set; }

    public virtual ICollection<GateDevice> GateDevices { get; set; }
    public virtual ICollection<UserDevice> UserDevices { get; set; }
    public virtual ApplicationUser User { get; set; }
    public virtual Company Company { get; set; }
}