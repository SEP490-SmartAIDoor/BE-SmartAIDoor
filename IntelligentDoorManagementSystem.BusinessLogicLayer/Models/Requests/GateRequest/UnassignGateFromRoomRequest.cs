namespace BusinessLogicLayer.Models.Requests.GateRequest;

public class UnassignGateFromRoomRequest
{
    public Guid GateId { get; set; }
    public Guid RoomId { get; set; }
    public int Quantity { get; set; }
}