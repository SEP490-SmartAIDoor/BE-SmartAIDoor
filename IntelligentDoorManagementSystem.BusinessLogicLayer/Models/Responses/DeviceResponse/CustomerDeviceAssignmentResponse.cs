namespace BusinessLogicLayer.Models.Responses.DeviceResponse;

public class CustomerDeviceAssignmentResponse
{
    public Guid GateId { get; set; }
    public string GateName { get; set; }
    public string RoomNumber { get; set; }
    public string Floor { get; set; }
    public string Location { get; set; }
    public int AssignedQuantity { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
}