namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.UserResponse;

public class UserDetailResponse
{
    public Guid Id { get; set; }
    public string PersonName { get; set; }
    public string Email { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public string? Gender { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Address { get; set; }
    public string? OrganizationName { get; set; }
    public string? CompanyName { get; set; }
    public bool IsActive { get; set; }
    public IEnumerable<UserRoleResponse> UserRoles { get; set; }
    public IEnumerable<OrderResponse> Orders { get; set; }
}