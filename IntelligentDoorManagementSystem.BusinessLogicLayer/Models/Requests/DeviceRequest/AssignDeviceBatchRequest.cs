namespace BusinessLogicLayer.Models.Requests.DeviceRequest;

public class AssignDeviceBatchRequest : BaseRequest
{
    public Guid DeviceID { get; set; }
    public Guid RoomID { get; set; }
    public DateTime StartDate { get; set; }
}