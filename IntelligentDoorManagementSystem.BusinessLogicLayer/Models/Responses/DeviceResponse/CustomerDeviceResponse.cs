using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace BusinessLogicLayer.Models.Responses.DeviceResponse;

public class CustomerDeviceResponse
{
    public Guid Id { get; set; }
    public string DeviceName { get; set; }
    public string SerialNumber { get; set; }
    public string Manufacturer { get; set; }
    public string Model { get; set; }
    public DeviceStatus Status { get; set; }
    public DateTime ManufactureDate { get; set; }
    public int TotalQuantity { get; set; }
    public int AssignedQuantity { get; set; }
    public int AvailableQuantity { get; set; }
    public Guid? CompanyId { get; set; }
    public string CompanyName { get; set; }
    public Guid? OrganizationId { get; set; }
    public string OrganizationName { get; set; }
    public List<CustomerDeviceAssignmentResponse> GateAssignments { get; set; } =
        new List<CustomerDeviceAssignmentResponse>();
}