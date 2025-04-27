namespace BusinessLogicLayer.Models.Requests.GateRequest;

public class AssignGateBatchRequest : BaseRequest
{
    public Guid RoomID { get; set; }
}