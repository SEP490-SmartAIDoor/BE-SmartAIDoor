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
}