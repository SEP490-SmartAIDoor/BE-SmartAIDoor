using System.ComponentModel.DataAnnotations;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Requests.AuthenticationRequest;

public class LoginRequest
{
    [Required]
    [EmailAddress]
    public string Email { get; set; }
    public string PasswordHash { get; set; }
}