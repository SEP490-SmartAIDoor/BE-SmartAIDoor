using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.CompanyType;

public class CompanyTypeResponse
{
    public Guid Id { get; set; }
    public TypeName TypeName { get; set; }
    public string? Code { get; set; }
    public bool? IsDeleted { get; set; }
}
