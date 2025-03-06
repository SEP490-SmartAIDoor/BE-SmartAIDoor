using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Configuration;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services;

public class EmailService : IEmailService
{
    private readonly IConfiguration _configuration;

    public EmailService(IConfiguration configuration)
    {
        _configuration = configuration;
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
            .Replace("{{LoginUrl}}", "https://smartaidoor.com/login"); // Thay thế bằng URL thực tế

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
}