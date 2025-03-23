namespace BusinessLogicLayer.Models.Responses.DeviceResponse;

public class CustomerInfoResponse
{
    public Guid UserId { get; set; }
    public string PersonName { get; set; }
    public string Email { get; set; }
    public string OrganizationName { get; set; }
}