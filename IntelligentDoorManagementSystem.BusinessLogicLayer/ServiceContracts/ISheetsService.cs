using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.DTO;

namespace BusinessLogicLayer.ServiceContracts;

public interface ISheetsService
{
    /// <summary>
    /// Lấy dữ liệu từ Google Sheet theo spreadsheetId và phạm vi (range) chỉ định.
    /// </summary>
    /// <param name="spreadsheetId">ID của Google Sheet</param>
    /// <param name="range">Phạm vi dữ liệu, ví dụ: "Sheet1!A1:D10"</param>
    /// <returns>Một danh sách các hàng (mỗi hàng là danh sách các ô)</returns>
    Task<IList<IList<object>>> GetSheetValuesAsync(string spreadsheetId, string range);
    Task<SubscriptionRequestDto> GetRequestByIdAsync(string spreadsheetId, string range, int requestId);
    Task<List<SubscriptionRequestDto>> GetAllRequestsAsync(string spreadsheetId, string range);
}