namespace BusinessLogicLayer.Models.Requests.DeviceRequest;

public class CreateDeviceRequest
{
    public string DeviceName { get; set; }
    public string SerialNumber { get; set; }
    public DateTime ManufactureDate { get; set; }
    public string Manufacturer { get; set; }
    public string Model { get; set; }
    public double Price { get; set; }
}