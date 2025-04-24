using BusinessLogicLayer.Models.Responses.DeviceResponse;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;

public interface IEmailService
{
    Task SendRegisterOtpAsync(string to, string otp, int expiryMinutes);
    Task SendEmployeeLoginCodeAsync(string employeeEmail, string employeeName, string loginCode);

    Task<string> GenerateExpirationEmailContentAsync(
        string userName,
        string subscriptionNames,
        int daysRemaining,
        DateTime expirationDate,
        string companyName,
        Guid orderId);

    Task<string> GenerateExpiredEmailContentAsync(
        string userName,
        string subscriptionNames,
        DateTime expirationDate,
        string companyName,
        Guid orderId);

    Task SendForgotPasswordCodeAsync(string to, string otp, int expiryMinutes);
    Task SendEmailsAsync(string to, string subject, string htmlBody);
    Task SendApprovalEmailAsync(string to, string fullName, string organizationName, string companyName, Guid orderId);
    Task SendRejectEmailAsync(string to, string fullName, string organizationName, string companyName, string reason);

    Task SendEmployeeFaceApprovalEmailAsync(
        string employeeEmail,
        string employeeName,
        string organizationName,
        string companyName);

    Task SendEmployeeFaceRejectEmailAsync(
        string employeeEmail,
        string employeeName,
        string organizationName,
        string companyName,
        string declineReason);

    Task SendEmployeeFaceExpiredEmailAsync(
        string employeeEmail,
        string employeeName,
        string organizationName,
        string companyName);

    Task SendOvertimeApprovalResultEmailAsync(
        string to,
        string fullName,
        string orgName,
        string companyName,
        string date,
        string timeRange,
        string location,
        bool isApproved,
        string? reason = null);

    Task SendOvertimeNotificationAsync(
        string toEmail,
        string userName,
        string employeeName,
        DateTime date,
        TimeSpan startTime,
        TimeSpan endTime,
        string reason);

    Task SendDeviceAssignmentEmailAsync(
        string customerEmail,
        string customerName,
        string organizationName,
        string companyName,
        List<DeviceAssignmentDetailsForEmail> devices);
}