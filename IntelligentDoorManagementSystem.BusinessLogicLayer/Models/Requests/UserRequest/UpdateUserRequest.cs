namespace BusinessLogicLayer.Models.Requests.UserRequest;

public class UpdateUserRequest
{
    public string PersonName { get; set; }
    public string Email { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public string? Gender { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Address { get; set; }
}