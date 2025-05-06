namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.DTO;

/// DTO chứa thông tin yêu cầu hỗ trợ kỹ thuật từ Google Sheets
public class SupportRequestDto
{
    public int? Id { get; set; }                        //ID (N)
    public string CreatedDate { get; set; }             // Dấu thời gian
    public string ContactName { get; set; }             // Tên của bạn
    public string Email { get; set; }                   // Email
    public string PhoneNumber { get; set; }             // Số điện thoại
    public string Organization { get; set; }            // Tổ chức
    public string Company { get; set; }                 // Công ty
    public string IssueType { get; set; }               // Loại vấn đề cần hỗ trợ
    public string IssueDescription { get; set; }        // Mô tả chi tiết vấn đề
    public string ImpactLevel { get; set; }             // Mức độ ảnh hưởng
    public string SystemUsed { get; set; }              // Hệ thống đang sử dụng
    public string HasOccurredBefore { get; set; }       // Vấn đề này đã từng xảy ra chưa
    public string AttachmentFileId { get; set; }        // File ID Google Drive
    public string AdditionalFeedback { get; set; }      // Góp ý thêm
    public string Status { get; set; }
}
