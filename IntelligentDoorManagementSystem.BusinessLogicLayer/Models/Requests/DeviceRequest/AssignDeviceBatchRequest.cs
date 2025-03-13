namespace BusinessLogicLayer.Models.Requests.DeviceRequest;

public class AssignDeviceBatchRequest : BaseRequest
{
    public Guid GateID { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public int Quantity { get; set; }
}