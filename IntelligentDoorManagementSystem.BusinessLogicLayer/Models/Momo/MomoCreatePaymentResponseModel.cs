using System.Text.Json.Serialization;

namespace SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities.Momo;

public class MomoCreatePaymentResponseModel
{
    public string PartnerCode { get; set; }
    public string OrderId { get; set; }
    public string RequestId { get; set; }
    public int Amount { get; set; }
    public long ResponseTime { get; set; }
    public string Message { get; set; }
    public int ResultCode { get; set; }

    [JsonPropertyName("payUrl")]
    public string PayUrl { get; set; }  // ✅ Đảm bảo tên đúng với API MoMo

    [JsonPropertyName("deeplink")]
    public string Deeplink { get; set; }  // ✅ Đảm bảo tên đúng

    [JsonPropertyName("qrCodeUrl")]
    public string QrCodeUrl { get; set; }  // ✅ Thêm QR code link
}

