using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.DTO;

namespace BusinessLogicLayer.ServiceContracts;

public interface ISheetsService
{
    Task<BaseResponse<IList<IList<object>>>> GetSheetValuesAsync(string spreadsheetId, string range);
    Task<BaseResponse<SubscriptionRequestDto>> GetRequestByIdAsync(string spreadsheetId, string range, int requestId);
    Task<BaseResponse<List<SubscriptionRequestDto>>> GetAllRequestsAsync(string spreadsheetId, string range);
    Task<BaseResponse<int?>> GetRowIndexByRequestIdAsync(string spreadsheetId, string range, int requestId);
    Task<BaseResponse<int?>> GetRowIndexSupportByRequestIdAsync(string spreadsheetId, string range, int requestId);
    Task<BaseResponse<bool>> UpdateRequestStatusAsync(string spreadsheetId, int rowIndex, string status);
    Task<BaseResponse<bool>> UpdateSupportRequestStatusAsync(string spreadsheetId, int rowIndex, string status);

    Task<BaseResponse<List<SupportRequestDto>>> GetAllSupportRequestsAsync(string spreadsheetId,
        string range);

    Task<string> GetFileAsBase64Async(string fileId);
}