namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.AuthenticationResponse;

public class AuthResponse
{
    public string Token { get; set; }
    public DateTime Expiration { get; set; }
    // Thêm thông báo OTP để gửi phản hồi đăng ký
    public string Message { get; set; } // Thông báo trạng thái, ví dụ: "OTP đã được gửi đến email của bạn."

    public string Email { get; set; } // Email mà OTP đã được gửi đến
}