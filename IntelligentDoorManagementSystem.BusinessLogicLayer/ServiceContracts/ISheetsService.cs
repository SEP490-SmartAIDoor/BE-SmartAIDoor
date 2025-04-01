using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.DTO;

namespace BusinessLogicLayer.ServiceContracts;

public interface ISheetsService
{
    Task<IList<IList<object>>> GetSheetValuesAsync(string spreadsheetId, string range);
    Task<SubscriptionRequestDto> GetRequestByIdAsync(string spreadsheetId, string range, int requestId);
    Task<List<SubscriptionRequestDto>> GetAllRequestsAsync(string spreadsheetId, string range);
    Task<int?> GetRowIndexByRequestIdAsync(string spreadsheetId, string range, int requestId);
    Task UpdateRequestStatusAsync(string spreadsheetId, int rowIndex, string status);
}