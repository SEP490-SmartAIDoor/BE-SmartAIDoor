namespace BusinessLogicLayer.Models.Responses.DeviceResponse;

public class InstallationInfo
{
    public DateTime? StartDate { get; set; }
    public Guid GateId { get; set; }
    public string GateName { get; set; }
    public Guid RoomId { get; set; }
    public string RoomName { get; set; }
    public string Floor { get; set; }
    public string RoomNumber { get; set; }
    public Guid LocationId { get; set; }
    public string Address { get; set; }
    public string City { get; set; }
    public string District { get; set; }
}