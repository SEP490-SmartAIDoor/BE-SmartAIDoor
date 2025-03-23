namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.GateResponse;

public class UnassignGateFromRoomResponse
{
    public Guid GateId { get; set; }
    public Guid RoomId { get; set; }
    public int UnassignedQuantity { get; set; }
    public int RemainingAssignedQuantity { get; set; }
}