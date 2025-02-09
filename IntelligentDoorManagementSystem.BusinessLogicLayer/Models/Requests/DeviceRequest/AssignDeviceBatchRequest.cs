namespace BusinessLogicLayer.Models.Requests.DeviceRequest;

public class AssignDeviceBatchRequest : BaseRequest
{
    public Guid GateID { get; set; }
    public DateTime InstallDate { get; set; }
    public int Quantity { get; set; }
}