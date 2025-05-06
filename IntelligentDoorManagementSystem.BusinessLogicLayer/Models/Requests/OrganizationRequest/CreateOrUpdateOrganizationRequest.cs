using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using BusinessLogicLayer.Models.Requests;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Requests.OrganizationRequest;

public class CreateOrUpdateOrganizationRequest : BaseRequest
{
    public Guid Id { get; set; }
    [JsonIgnore]
    public Guid UserID { get; set; }
    public string OrganizationName { get; set; }

    [JsonIgnore]
    public OrganizationStatus Status { get; set; }
    public string Address { get; set; }
    public string Email { get; set; }
    public string PhoneNumber { get; set; }
    public string TaxCode { get; set; }
}
