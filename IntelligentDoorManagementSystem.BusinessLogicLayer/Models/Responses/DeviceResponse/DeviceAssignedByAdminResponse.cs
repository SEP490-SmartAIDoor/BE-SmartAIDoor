namespace BusinessLogicLayer.Models.Responses.DeviceResponse;

public class DeviceAssignedByAdminResponse
{
    public Guid DeviceId { get; set; }
    public string DeviceName { get; set; }
    public string SerialNumber { get; set; }
    public string Model { get; set; }
    public int TotalQuantity { get; set; }
    public int TotalAssigned { get; set; }
    public Guid? CompanyId { get; set; }
    public CustomerInfoResponse CustomerInfo { get; set; }
    public List<InstallationInfo> InstallationDates { get; set; } = new List<InstallationInfo>();
}