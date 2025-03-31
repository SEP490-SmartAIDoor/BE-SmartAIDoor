namespace BusinessLogicLayer.Models.Requests.DeviceRequest;

public class UnassignDeviceFromCustomerRequest
{
    public Guid UserID { get; set; }
    public Guid DeviceId { get; set; }
    public int Quantity { get; set; }
}