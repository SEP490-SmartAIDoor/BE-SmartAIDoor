namespace BusinessLogicLayer.Models.Responses.DeviceResponse;

public class InstallationInfo
{
    public DateTime? StartDate { get; set; }
    public Guid GateId { get; set; }
    public string GateName { get; set; }
}