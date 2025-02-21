using DataAccessLayer.Enums;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Requests.AuthenticationRequest;

public class EmployeeLoginRequest
{
    public string Email { get; set; }
    public string Code { get; set; }
    public LoginType LoginType { get; set; } = LoginType.Mobile;
}