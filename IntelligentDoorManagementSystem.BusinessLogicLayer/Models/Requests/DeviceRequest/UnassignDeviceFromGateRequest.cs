namespace BusinessLogicLayer.Models.Requests.DeviceRequest;

public class UnassignDeviceFromGateRequest
{
    public Guid DeviceId { get; set; }
    public Guid GateId { get; set; }
    public int Quantity { get; set; }
}