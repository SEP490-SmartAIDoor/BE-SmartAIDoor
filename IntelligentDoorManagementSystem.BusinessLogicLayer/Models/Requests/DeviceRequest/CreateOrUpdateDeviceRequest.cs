using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace BusinessLogicLayer.Models.Requests.DeviceRequest;

public class CreateOrUpdateDeviceRequest : BaseRequest
{
    public string DeviceName { get; set; }
    public string SerialNumber { get; set; }
    public DateTime ManufactureDate { get; set; }
    public string Manufacturer { get; set; }
    public string Model { get; set; }
    public double Price { get; set; }
    public DeviceStatus? Status { get; set; }
    public DateTime? LastMaintenanceDate { get; set; }
    public int Quantity { get; set; }
}