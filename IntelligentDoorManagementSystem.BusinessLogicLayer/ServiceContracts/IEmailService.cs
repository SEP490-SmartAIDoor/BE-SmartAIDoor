namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;

public interface IEmailService
{
    Task SendRegisterOtpAsync(string to, string otp, int expiryMinutes);
    Task SendEmployeeLoginCodeAsync(string employeeEmail, string employeeName, string loginCode);
    Task SendForgotPasswordCodeAsync(string to, string otp, int expiryMinutes);
}
