namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;

public interface IEmailService
{
    Task SendEmailAsync(string to, string subject, string otp, int expiryMinutes);
    Task SendEmailsAsync(string to, string subject, string htmlBody);
}
