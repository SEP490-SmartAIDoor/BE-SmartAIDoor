namespace BusinessLogicLayer.Models.Requests.GateRequest;

public class AssignGateBatchRequest : BaseRequest
{
    public Guid RoomID { get; set; }
    public int Quantity { get; set; }
    public DateTime InstallDate { get; set; }
}