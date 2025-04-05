using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Configuration;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;

namespace BusinessLogicLayer.Services;

public class EmailService : IEmailService
{
    private readonly IConfiguration _configuration;

    public EmailService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public async Task SendRegisterOtpAsync(string to, string otp, int expiryMinutes)
    {
        var template = await GetEmailTemplateAsync("RegisterOtpEmailTemplate.html");

        var emailBody = template
            .Replace("{{OTP}}", otp)
            .Replace("{{ExpiryMinutes}}", expiryMinutes.ToString())
            .Replace("{{Email}}", to);

        await SendEmailInternalAsync(to, "Xác thực OTP đăng ký", emailBody);
    }

    public async Task SendEmailsAsync(string to, string subject, string htmlBody)
    {
        await SendEmailInternalAsync(to, subject, htmlBody);
    }

    public async Task SendEmployeeLoginCodeAsync(string employeeEmail, string employeeName, string loginCode)
    {
        var template = await GetEmailTemplateAsync("CodeEmailTemplate.html");

        var emailBody = template
            .Replace("{{EmployeeName}}", employeeName)
            .Replace("{{EmployeeEmail}}", employeeEmail)
            .Replace("{{LoginCode}}", loginCode);

        await SendEmailInternalAsync(employeeEmail, "Thông Tin Đăng Nhập - Smart AI Door", emailBody);
    }

    public async Task SendForgotPasswordCodeAsync(string to, string otp, int expiryMinutes)
    {
        var template = await GetEmailTemplateAsync("ForgotPasswordEmailTemplate.html");

        var emailBody = template
            .Replace("{{OTP}}", otp)
            .Replace("{{ExpiryMinutes}}", expiryMinutes.ToString())
            .Replace("{{Email}}", to);

        await SendEmailInternalAsync(to, "Mã OTP đặt lại mật khẩu", emailBody);
    }

    public async Task SendApprovalEmailAsync(string to, string fullName, string organizationName, string companyName,
        Guid orderId)
    {
        var template = await GetEmailTemplateAsync("ApproveEmailTemplate.html");
        string baseUrl = _configuration["ApprovalBaseUrl"] ?? "https://fe-smartaidoor.vercel.app";
        string approvalLink = $"{baseUrl}/landing/payment/{orderId}";

        var emailBody = template.Replace("{{CustomerName}}", fullName)
            .Replace("{{OrganizationName}}", organizationName)
            .Replace("{{CompanyName}}", companyName)
            .Replace("{{ApprovalLink}}", approvalLink);

        await SendEmailInternalAsync(to, "Yêu cầu đăng ký của bạn đã được phê duyệt", emailBody);
    }

    public async Task SendRejectEmailAsync(string to, string fullName, string organizationName, string companyName,
        string reason)
    {
        var template = await GetEmailTemplateAsync("RejectEmailTemplate.html");

        var emailBody = template.Replace("{{CustomerName}}", fullName)
            .Replace("{{OrganizationName}}", organizationName)
            .Replace("{{CompanyName}}", companyName)
            .Replace("{{Reason}}", string.IsNullOrWhiteSpace(reason) ? "Không có lý do cụ thể." : reason);

        await SendEmailInternalAsync(to, "Yêu cầu đăng ký của bạn đã bị từ chối", emailBody);
    }

    public async Task<string> GenerateExpirationEmailContentAsync(
        string userName,
        string subscriptionNames,
        int daysRemaining,
        DateTime expirationDate,
        string companyName,
        Guid orderId)
    {
        var template = await GetEmailTemplateAsync("ExpirationEmailTemplate.html");
        string baseUrl = _configuration["RenewalBaseUrl"] ?? "https://fe-smartaidoor.vercel.app";
        string renewalLink = $"{baseUrl}/landing/payment/{orderId}";

        return template
            .Replace("{{UserName}}", userName)
            .Replace("{{SubscriptionNames}}", subscriptionNames)
            .Replace("{{DaysRemaining}}", daysRemaining.ToString())
            .Replace("{{ExpirationDate}}", expirationDate.ToString("dd/MM/yyyy"))
            .Replace("{{CompanyName}}", companyName)
            .Replace("{{OrderId}}", orderId.ToString())
            .Replace("{{RenewalLink}}", renewalLink);
    }

    public async Task<string> GenerateExpiredEmailContentAsync(
        string userName,
        string subscriptionNames,
        DateTime expirationDate,
        string companyName,
        Guid orderId)
    {
        var template = await GetEmailTemplateAsync("ExpiredEmailTemplate.html");
        string baseUrl = _configuration["RenewalBaseUrl"] ?? "https://fe-smartaidoor.vercel.app";
        string renewalLink = $"{baseUrl}/landing/payment/{orderId}";

        return template
            .Replace("{{UserName}}", userName)
            .Replace("{{SubscriptionNames}}", subscriptionNames)
            .Replace("{{ExpirationDate}}", expirationDate.ToString("dd/MM/yyyy"))
            .Replace("{{CompanyName}}", companyName)
            .Replace("{{OrderId}}", orderId.ToString())
            .Replace("{{RenewalLink}}", renewalLink);
    }


    private async Task SendEmailInternalAsync(string to, string subject, string htmlBody)
    {
        var smtpClient = new SmtpClient
        {
            Host = _configuration["SMTP:Host"],
            Port = int.Parse(_configuration["SMTP:Port"]),
            Credentials = new NetworkCredential(
                _configuration["SMTP:Username"],
                _configuration["SMTP:Password"]
            ),
            EnableSsl = true,
        };

        var mailMessage = new MailMessage
        {
            From = new MailAddress(_configuration["SMTP:Username"]),
            Subject = subject,
            Body = htmlBody,
            IsBodyHtml = true,
        };

        mailMessage.To.Add(to);

        await smtpClient.SendMailAsync(mailMessage);
    }

    private async Task<string> GetEmailTemplateAsync(string templateFileName)
    {
        var templatePath = Path.Combine(Directory.GetCurrentDirectory(), "Templates", templateFileName);
        if (!File.Exists(templatePath))
            throw new FileNotFoundException("Không tìm thấy email template.", templatePath);

        var template = await File.ReadAllTextAsync(templatePath);
        return template;
    }
}