namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;

public interface IEmailService
{
    Task SendEmailAsync(string to, string subject, string otp, int expiryMinutes);
    Task SendEmailsAsync(string to, string subject, string htmlBody);
    Task SendEmployeeLoginCodeAsync(string employeeEmail, string employeeName, string loginCode);
    Task<string> GenerateExpirationEmailContentAsync(string userName, string subscriptionNames, int daysRemaining, DateTime expirationDate, string companyName, Guid companyId, Guid organizationId);
    Task<string> GenerateExpiredEmailContentAsync(string userName, string subscriptionNames, DateTime expirationDate, string companyName, Guid companyId, Guid organizationId);
}
