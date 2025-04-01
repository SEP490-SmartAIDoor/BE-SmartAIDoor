using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Configuration;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services;

public class EmailService : IEmailService
{
    private readonly IConfiguration _configuration;
    private readonly IDistributedCache _cache;

    public EmailService(IConfiguration configuration, IDistributedCache cache)
    {
        _configuration = configuration;
        _cache = cache;
    }

    public async Task SendRegisterOtpAsync(string to, string otp, int expiryMinutes)
    {
        var htmlTemplatePath = Path.Combine(
            Directory.GetCurrentDirectory(),
            "Templates",
            "RegisterOtpEmailTemplate.html"
        );
        var emailBody = await File.ReadAllTextAsync(htmlTemplatePath);

        emailBody = emailBody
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
        var htmlTemplatePath = Path.Combine(
            Directory.GetCurrentDirectory(),
            "Templates",
            "CodeEmailTemplate.html"
        );
        var emailBody = await File.ReadAllTextAsync(htmlTemplatePath);

        emailBody = emailBody
            .Replace("{{EmployeeName}}", employeeName)
            .Replace("{{EmployeeEmail}}", employeeEmail)
            .Replace("{{LoginCode}}", loginCode)
            .Replace("{{LoginUrl}}", "https://smartaidoor.com/login");

        await SendEmailInternalAsync(
            employeeEmail,
            "Thông Tin Đăng Nhập - Smart AI Door",
            emailBody
        );
    }

    public async Task SendForgotPasswordCodeAsync(string to, string otp, int expiryMinutes)
    {
        var htmlTemplatePath = Path.Combine(
            Directory.GetCurrentDirectory(),
            "Templates",
            "ForgotPasswordEmailTemplate.html"
        );
        var emailBody = await File.ReadAllTextAsync(htmlTemplatePath);

        emailBody = emailBody
            .Replace("{{OTP}}", otp)
            .Replace("{{ExpiryMinutes}}", expiryMinutes.ToString())
            .Replace("{{Email}}", to);

        await SendEmailInternalAsync(to, "Mã OTP đặt lại mật khẩu", emailBody);
    }

    private async Task SendEmailInternalAsync(string to, string subject, string htmlBody)
    {
        var smtpClient = new SmtpClient
        {
            Host = _configuration["SMTP:Host"],
            Port = int.Parse(_configuration["SMTP:Port"]),
            Credentials = new System.Net.NetworkCredential(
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
        {
            throw new FileNotFoundException("Không tìm thấy email template.", templatePath);
        }

        var template = await File.ReadAllTextAsync(templatePath);
        return template;
    }

    public async Task<string> GenerateExpirationEmailContentAsync(string userName, string subscriptionNames,
        int daysRemaining,
        DateTime expirationDate, string companyName, Guid companyId, Guid organizationId)
    {
        var template = await GetEmailTemplateAsync("ExpirationEmailTemplate.html");

        template = template.Replace("{UserName}", userName)
            .Replace("{SubscriptionNames}", subscriptionNames)
            .Replace("{DaysRemaining}", daysRemaining.ToString())
            .Replace("{ExpirationDate}", expirationDate.ToString("dd/MM/yyyy"))
            .Replace("{CompanyName}", companyName)
            .Replace("{CompanyId}", companyId.ToString())
            .Replace("{OrganizationId}", organizationId.ToString());

        return template;
    }

    public async Task<string> GenerateExpiredEmailContentAsync(string userName, string subscriptionNames,
        DateTime expirationDate, string companyName, Guid companyId, Guid organizationId)
    {
        var template = await GetEmailTemplateAsync("ExpiredEmailTemplate.html");

        template = template.Replace("{UserName}", userName)
            .Replace("{SubscriptionNames}", subscriptionNames)
            .Replace("{ExpirationDate}", expirationDate.ToString("dd/MM/yyyy"))
            .Replace("{CompanyName}", companyName)
            .Replace("{CompanyId}", companyId.ToString())
            .Replace("{OrganizationId}", organizationId.ToString());

        return template;
    }

    public async Task SendApprovalEmailAsync(string to, string fullName, string organizationName, string companyName,
        Guid orderId)
    {
        // Tạo ApprovalLink từ configuration
        string baseUrl = _configuration["ApprovalBaseUrl"] ?? "http://localhost:4200";
        string approvalLink = $"{baseUrl}/landing/payment/{orderId}";

        // Đọc file template "ApproveEmailTemplate.html"
        var template = await GetEmailTemplateAsync("ApproveEmailTemplate.html");

        // Thay thế các placeholder
        template = template.Replace("{{CustomerName}}", fullName)
            .Replace("{{OrganizationName}}", organizationName)
            .Replace("{{CompanyName}}", companyName)
            .Replace("{{ApprovalLink}}", approvalLink);

        string subject = "Yêu cầu đăng ký của bạn đã được phê duyệt";
        await SendEmailInternalAsync(to, subject, template);
    }

    public async Task SendRejectEmailAsync(string to, string fullName, string organizationName, string companyName,
        string reason)
    {
        // Đọc file template "RejectEmailTemplate.html"
        var template = await GetEmailTemplateAsync("RejectEmailTemplate.html");

        // Thay thế các placeholder (nếu reason null hoặc rỗng, sử dụng "Không có lý do cụ thể.")
        template = template.Replace("{{CustomerName}}", fullName)
            .Replace("{{OrganizationName}}", organizationName)
            .Replace("{{CompanyName}}", companyName)
            .Replace("{{Reason}}", string.IsNullOrWhiteSpace(reason) ? "Không có lý do cụ thể." : reason);

        string subject = "Yêu cầu đăng ký của bạn đã bị từ chối";
        await SendEmailInternalAsync(to, subject, template);
    }
}