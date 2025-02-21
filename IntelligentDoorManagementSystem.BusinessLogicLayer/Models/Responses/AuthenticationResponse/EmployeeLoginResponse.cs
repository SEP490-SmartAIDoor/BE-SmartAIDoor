namespace BusinessLogicLayer.Models.Responses.AuthenticationResponse;

public class EmployeeLoginResponse
{
    public bool IsSucceed { get; set; }
    public string Message { get; set; }
    public string Token { get; set; }
    public string RefreshToken { get; set; }
    public DateTime? Expiration { get; set; }
    public Guid EmployeeId { get; set; }
    public Guid CustomerId { get; set; }
    public string Email { get; set; }
    public string EmployeeName { get; set; }
    public string CompanyName { get; set; }
}