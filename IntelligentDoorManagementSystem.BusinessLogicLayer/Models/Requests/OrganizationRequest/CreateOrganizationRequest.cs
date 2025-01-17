using System.ComponentModel.DataAnnotations;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Requests.OrganizationRequest;

public class CreateOrganizationRequest
{
    [Required]
    public Guid UserID { get; set; }

    [Required]
    [MaxLength(200)]
    public string OrganizationName { get; set; }

    [Required]
    [MaxLength(500)]
    public string Address { get; set; }

    [Required]
    [EmailAddress]
    public string Email { get; set; }

    [Required]
    [Phone]
    public string PhoneNumber { get; set; }

    [Required]
    public string TaxCode { get; set; }
}
