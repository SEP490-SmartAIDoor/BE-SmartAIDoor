using System.Net;
using System.Net.Mail;
using System.Text;
using BusinessLogicLayer.Models.Responses.DeviceResponse;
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

    public async Task SendEmployeeFaceApprovalEmailAsync(
        string employeeEmail,
        string employeeName,
        string organizationName,
        string companyName)
    {
        var template = await GetEmailTemplateAsync("EmployeeFaceApproveEmailTemplate.html");
        var expiryNotice =
            "Lưu ý: khuôn mặt của bạn cần phải đăng ký lại sau 6 tháng. Khuyến nghị nên đăng ký mỗi tháng một lần.";
        var body = template
            .Replace("{{EmployeeName}}", employeeName)
            .Replace("{{OrganizationName}}", organizationName)
            .Replace("{{CompanyName}}", companyName)
            .Replace("{{ExpiryNotice}}", expiryNotice);

        await SendEmailInternalAsync(
            employeeEmail,
            "Khuôn mặt của bạn đã được phê duyệt – Smart AI Door",
            body);
    }

    public async Task SendEmployeeFaceRejectEmailAsync(
        string employeeEmail,
        string employeeName,
        string organizationName,
        string companyName,
        string declineReason)
    {
        var template = await GetEmailTemplateAsync("EmployeeFaceDeclineEmailTemplate.html");
        var reasonText = string.IsNullOrWhiteSpace(declineReason)
            ? "Không có lý do cụ thể."
            : declineReason;
        var reRegisterNotice = "Khuyến nghị nên đăng ký mỗi tháng một lần.";
        var body = template
            .Replace("{{EmployeeName}}", employeeName)
            .Replace("{{OrganizationName}}", organizationName)
            .Replace("{{CompanyName}}", companyName)
            .Replace("{{DeclineReason}}", reasonText)
            .Replace("{{ReRegisterNotice}}", reRegisterNotice);

        await SendEmailInternalAsync(
            employeeEmail,
            "Khuôn mặt của bạn đã bị từ chối – Smart AI Door",
            body);
    }

    public async Task SendEmployeeFaceExpiredEmailAsync(
        string employeeEmail,
        string employeeName,
        string organizationName,
        string companyName)
    {
        var template = await GetEmailTemplateAsync("FaceExpiredEmailTemplate.html");
        var reRegisterNotice = "Khuyến nghị nên đăng ký mỗi tháng một lần.";

        var body = template
            .Replace("{{EmployeeName}}", employeeName)
            .Replace("{{OrganizationName}}", organizationName)
            .Replace("{{CompanyName}}", companyName)
            .Replace("{{ReRegisterNotice}}", reRegisterNotice);

        await SendEmailInternalAsync(
            employeeEmail,
            "Khuôn mặt của bạn đã hết hạn – Smart AI Door",
            body);
    }

    public async Task SendOvertimeApprovalResultEmailAsync(
        string to,
        string fullName,
        string orgName,
        string companyName,
        string date,
        string timeRange,
        string location,
        bool isApproved,
        string? reason = null)
    {
        var template = await GetEmailTemplateAsync("OvertimeApprovalResultEmailTemplate.html");

        var statusText = isApproved ? "đã được phê duyệt" : "đã bị từ chối";
        var highlightColor = isApproved ? "#4CAF50" : "#FF0000";
        var reasonSection = !string.IsNullOrWhiteSpace(reason)
            ? $"<p><strong>Lý do:</strong> {reason}</p>"
            : "";

        var emailBody = template
            .Replace("{{EmployeeName}}", fullName)
            .Replace("{{OrganizationName}}", orgName)
            .Replace("{{CompanyName}}", companyName)
            .Replace("{{Date}}", date)
            .Replace("{{TimeRange}}", timeRange)
            .Replace("{{Location}}", location)
            .Replace("{{StatusText}}", statusText)
            .Replace("{{HighlightColor}}", highlightColor)
            .Replace("{{ReasonSection}}", reasonSection);

        var subject = $"Yêu cầu làm thêm giờ của bạn {statusText}";
        await SendEmailInternalAsync(to, subject, emailBody);
    }

    public async Task SendOvertimeNotificationAsync(
        string toEmail,
        string userName,
        string employeeName,
        DateTime date,
        TimeSpan startTime,
        TimeSpan endTime,
        string reason)
    {
        // 1. Load template
        var template = await GetEmailTemplateAsync("OvertimeNotificationTemplate.html");

        // 2. Thay thế các placeholder
        var body = template
            .Replace("{{UserName}}", userName)
            .Replace("{{EmployeeName}}", employeeName)
            .Replace("{{Date}}", date.ToString("dd/MM/yyyy"))
            .Replace("{{TimeRange}}", $"{startTime:hh\\:mm\\:ss} - {endTime:hh\\:mm\\:ss}")
            .Replace("{{Reason}}", reason);

        // 3. Gửi email
        await SendEmailInternalAsync(toEmail,
            "Thông báo: Yêu cầu làm thêm giờ mới",
            body);
    }

    public async Task SendDeviceAssignmentEmailAsync(
        string customerEmail,
        string customerName,
        string organizationName,
        string companyName,
        List<DeviceAssignmentDetailsForEmail> devices)
    {
        var template = await GetEmailTemplateAsync("DeviceAssignmentEmailTemplate.html");

        var deviceListHtml = new StringBuilder();
        foreach (var device in devices)
        {
            deviceListHtml.Append($@"
        <div class='device-item'>
            <p><strong style=""color: #ffffff;"">Tên thiết bị:</strong> <span style=""color: #ffffff;"">{device.DeviceName}</span></p>
            <p><strong style=""color: #ffffff;"">Số sê-ri:</strong> <span style=""color: #e60000;"">{device.SerialNumber}</span></p>
            <p><strong style=""color: #ffffff;"">Mã thiết bị:</strong> <span style=""color: #e60000;"">{device.DeviceCode}</span></p>
            <p><strong style=""color: #ffffff;"">Mô hình:</strong> <span style=""color: #ffffff;"">{device.DeviceModel}</span></p>
        </div>");
        }

        var emailBody = template
            .Replace("{{CustomerName}}", customerName)
            .Replace("{{OrganizationName}}", organizationName)
            .Replace("{{CompanyName}}", companyName)
            .Replace("{{DeviceList}}", deviceListHtml.ToString())
            .Replace("{{CurrentYear}}", DateTime.Now.Year.ToString());

        await SendEmailInternalAsync(
            customerEmail,
            "Thông Báo: Phân Công Thiết Bị Mới - Smart AI Door",
            emailBody
        );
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