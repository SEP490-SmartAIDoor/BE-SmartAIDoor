namespace BusinessLogicLayer.Models.Responses.AuthenticationResponse;

public class EmployeeLoginResponse
{
    public Guid Id { get; set; }
    public bool IsSucceed { get; set; }
    public string Message { get; set; }
    public string Token { get; set; }
    public string RefreshToken { get; set; }
    public DateTime? Expiration { get; set; }
    public string Role { get; set; }
    public string Email { get; set; }
    public Guid EmployeeID { get; set; }
    public string EmployeeName { get; set; }
}