namespace BusinessLogicLayer.Models.Requests.DeviceRequest;

public class AssignDeviceToCustomerRequest
{
    public Guid DeviceId { get; set; }
    public Guid CustomerId { get; set; }
    public Guid CompanyId { get; set; }
}