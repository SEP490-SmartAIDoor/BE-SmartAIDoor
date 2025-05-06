using BusinessLogicLayer.ServiceContracts;
using Microsoft.AspNetCore.Mvc;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.DTO;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;

namespace IntelligentDoorManagementSystem.API.ApiControllers;

[ApiController]
[Route("api/[controller]")]
public class SheetsController : ControllerBase
{
    private readonly ISheetsService _sheetsService;
    private readonly ISubscriptionService _subscriptionService;
    private readonly IRequestApprovalService _requestApprovalService;

    public SheetsController(
        ISheetsService sheetsService,
        ISubscriptionService subscriptionService,
        IRequestApprovalService requestApprovalService)
    {
        _sheetsService = sheetsService;
        _subscriptionService = subscriptionService;
        _requestApprovalService = requestApprovalService;
    }

    [HttpPost("approve/{requestId}")]
    public async Task<ActionResult<BaseResponse<string>>> ApproveRequest(int requestId)
    {
        try
        {
            var result = await _requestApprovalService.ApproveRequestAsync(requestId);
            return Ok(result);
        }
        catch (Exception ex)
        {
            return BadRequest(BaseResponse<string>.ErrorResult(
                $"Lỗi khi phê duyệt yêu cầu ID = {requestId}", new List<string> { ex.Message }
            ));
        }
    }

    [HttpPost("reject/{requestId}")]
    public async Task<ActionResult<BaseResponse<string>>> RejectRequest(int requestId, [FromBody] string reason)
    {
        try
        {
            var result = await _requestApprovalService.RejectRequestAsync(requestId, reason);
            return Ok(result);
        }
        catch (Exception ex)
        {
            return BadRequest(BaseResponse<string>.ErrorResult(
                $"Lỗi khi từ chối yêu cầu ID = {requestId}", new List<string> { ex.Message }
            ));
        }
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<BaseResponse<SubscriptionRequestDto>>> GetRequestById(int id)
    {
        try
        {
            string spreadsheetId = "1IH5n7F1ApIUrDKwxoqCwt-SSTlJe2sEFxMu7oMUE17o";
            string range = "'Enterprise'!A1:M1000";

            var requestResult = await _sheetsService.GetRequestByIdAsync(spreadsheetId, range, id);
            if (!requestResult.Success || requestResult.Data == null)
            {
                return NotFound(
                    BaseResponse<SubscriptionRequestDto>.ErrorResult($"Không tìm thấy request với ID = {id}"));
            }

            return Ok(requestResult);
        }
        catch (Exception ex)
        {
            return BadRequest(BaseResponse<SubscriptionRequestDto>.ErrorResult(
                "Lỗi khi lấy yêu cầu", new List<string> { ex.Message }
            ));
        }
    }

    [HttpGet]
    public async Task<ActionResult<BaseResponse<List<SubscriptionRequestDto>>>> GetAllRequests()
    {
        try
        {
            string spreadsheetId = "1IH5n7F1ApIUrDKwxoqCwt-SSTlJe2sEFxMu7oMUE17o";
            string range = "'Enterprise'!A1:M1000";

            var requestsResult = await _sheetsService.GetAllRequestsAsync(spreadsheetId, range);
            return Ok(requestsResult);
        }
        catch (Exception ex)
        {
            return BadRequest(BaseResponse<List<SubscriptionRequestDto>>.ErrorResult(
                "Lỗi khi lấy danh sách yêu cầu", new List<string> { ex.Message }
            ));
        }
    }

    [HttpGet("read")]
    public async Task<IActionResult> ReadSheet()
    {
        // Thay YOUR_SPREADSHEET_ID và phạm vi cần lấy dữ liệu
        string spreadsheetId = "1IH5n7F1ApIUrDKwxoqCwt-SSTlJe2sEFxMu7oMUE17o";
        string range = "Support!A1:M1000";

        var values = await _sheetsService.GetSheetValuesAsync(spreadsheetId, range);
        return Ok(values);
    }

    [HttpGet("support")]
    public async Task<ActionResult<BaseResponse<List<SupportRequestDto>>>> GetAllSupportRequests()
    {
        try
        {
            string spreadsheetId = "1IH5n7F1ApIUrDKwxoqCwt-SSTlJe2sEFxMu7oMUE17o";
            string range = "Support!A1:O1000";

            var result = await _sheetsService.GetAllSupportRequestsAsync(spreadsheetId, range);
            return Ok(result);
        }
        catch (Exception ex)
        {
            return BadRequest(BaseResponse<List<SupportRequestDto>>.ErrorResult(
                "Lỗi khi lấy danh sách yêu cầu hỗ trợ.",
                new List<string> { ex.Message }
            ));
        }
    }

    [HttpGet("support/attachment/{fileId}")]
    public async Task<IActionResult> GetSupportAttachmentAsBase64(string fileId)
    {
        try
        {
            var base64 = await _sheetsService.GetFileAsBase64Async(fileId);
            if (string.IsNullOrEmpty(base64))
                return NotFound("Không tìm thấy file");

            return Ok(new { base64 });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = "Lỗi khi tải file", error = ex.Message });
        }
    }
    [HttpPost("support/approve/{requestId}")]
    public async Task<ActionResult<BaseResponse<bool>>> ApproveSupportRequest(int requestId)
    {
        try
        {
            string spreadsheetId = "1IH5n7F1ApIUrDKwxoqCwt-SSTlJe2sEFxMu7oMUE17o";
            string range = "Support!A1:O1000";

            var rowIndexResult = await _sheetsService.GetRowIndexSupportByRequestIdAsync(spreadsheetId, range, requestId);
            if (!rowIndexResult.Success || rowIndexResult.Data == null)
            {
                return NotFound(BaseResponse<bool>.ErrorResult($"Không tìm thấy yêu cầu hỗ trợ với ID = {requestId}"));
            }

            var updateResult = await _sheetsService.UpdateSupportRequestStatusAsync(spreadsheetId, rowIndexResult.Data.Value, "Đã duyệt");
            if (!updateResult.Success)
            {
                return BadRequest(updateResult);
            }

            return Ok(updateResult);
        }
        catch (Exception ex)
        {
            return BadRequest(BaseResponse<bool>.ErrorResult(
                $"Lỗi khi phê duyệt yêu cầu hỗ trợ ID = {requestId}", new List<string> { ex.Message }
            ));
        }
    }
}