using System.ComponentModel.DataAnnotations;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Requests.AuthenticationRequest;

public class RegisterRequest
{
    public string PersonName { get; set; }

    [Required]
    [EmailAddress]
    public string Email { get; set; }

    [Required]
    public string Password { get; set; }

    [Required]
    public string Address { get; set; }

    [Required]
    public string Gender { get; set; }

    [Required]
    public string PhoneNumber { get; set; }

    [Required]
    public DateTime DateOfBirth { get; set; }
}
