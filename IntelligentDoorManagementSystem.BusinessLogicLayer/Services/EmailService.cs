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

    public async Task SendEmailAsync(string to, string subject, string otp, int expiryMinutes)
    {
        var htmlTemplatePath = Path.Combine(
            Directory.GetCurrentDirectory(),
            "Templates",
            "OtpEmailTemplate.html"
        );
        var emailBody = await File.ReadAllTextAsync(htmlTemplatePath);

        // Replace placeholders in the email template
        emailBody = emailBody
            .Replace("{{OTP}}", otp)
            .Replace("{{ExpiryMinutes}}", expiryMinutes.ToString());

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
            Body = emailBody,
            IsBodyHtml = true,
        };

        mailMessage.To.Add(to);
        await smtpClient.SendMailAsync(mailMessage);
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
        string cacheKey = $"EmailTemplate_{templateFileName}";
        var template = await _cache.GetStringAsync(cacheKey);
        if (!string.IsNullOrEmpty(template))
        {
            return template;
        }

        var templatePath = Path.Combine(Directory.GetCurrentDirectory(), "Templates", templateFileName);
        if (!File.Exists(templatePath))
        {
            throw new FileNotFoundException("Không tìm thấy email template.", templatePath);
        }

        template = await File.ReadAllTextAsync(templatePath);
        
        var cacheOptions = new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(1)
        };

        await _cache.SetStringAsync(cacheKey, template, cacheOptions);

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
}