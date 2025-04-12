namespace BusinessLogicLayer.Models.Responses.DeviceResponse;

public class UnassignDeviceFromCustomerResponse
{
    public Guid DeviceId { get; set; }
    public string DeviceName { get; set; }
    public string SerialNumber { get; set; }
    public Guid UserID { get; set; }
    public string CustomerName { get; set; }
    public int UnassignedQuantity { get; set; }
    public int RemainingAssignedQuantity { get; set; }
}