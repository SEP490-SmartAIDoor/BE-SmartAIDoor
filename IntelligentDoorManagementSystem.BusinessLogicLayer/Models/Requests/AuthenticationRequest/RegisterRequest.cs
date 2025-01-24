using System.ComponentModel.DataAnnotations;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Requests.AuthenticationRequest;

public class RegisterRequest
{
    public string PersonName { get; set; }
    
    [Required]
    [EmailAddress]
    public string Email { get; set; }
    
    [Required]
    public string Password  { get; set; }
}