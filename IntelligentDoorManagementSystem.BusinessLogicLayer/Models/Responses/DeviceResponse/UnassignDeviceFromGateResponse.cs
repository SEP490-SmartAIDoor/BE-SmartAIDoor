namespace BusinessLogicLayer.Models.Responses.DeviceResponse;

public class UnassignDeviceFromGateResponse
{
    public Guid DeviceId { get; set; }
    public string DeviceName { get; set; }
    public string SerialNumber { get; set; }
    public Guid GateId { get; set; }
    public string GateName { get; set; }
    public int UnassignedQuantity { get; set; }
    public int RemainingAssignedQuantity { get; set; }
}