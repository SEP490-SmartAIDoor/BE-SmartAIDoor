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

    public SheetsController(ISheetsService sheetsService, ISubscriptionService subscriptionService)
    {
        _sheetsService = sheetsService;
        _subscriptionService = subscriptionService;
    }

    [HttpGet("read")]
    public async Task<IActionResult> ReadSheet()
    {
        // Thay YOUR_SPREADSHEET_ID và phạm vi cần lấy dữ liệu
        string spreadsheetId = "1IH5n7F1ApIUrDKwxoqCwt-SSTlJe2sEFxMu7oMUE17o";
        string range = "Sheet1!A1:Z1000";

        var values = await _sheetsService.GetSheetValuesAsync(spreadsheetId, range);
        return Ok(values);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetRequestById(int id)
    {
        string spreadsheetId = "1IH5n7F1ApIUrDKwxoqCwt-SSTlJe2sEFxMu7oMUE17o";
        string range = "'Sheet1'!A1:L100"; // Phạm vi tới cột K (có cột ID)

        var request = await _sheetsService.GetRequestByIdAsync(spreadsheetId, range, id);
        if (request == null)
            return NotFound($"Không tìm thấy request với ID = {id}");

        return Ok(request);
    }

    [HttpGet("requests")]
    public async Task<IActionResult> GetAllRequests()
    {
        string spreadsheetId = "1IH5n7F1ApIUrDKwxoqCwt-SSTlJe2sEFxMu7oMUE17o";
        string range = "'Sheet1'!A1:L1000";

        var requests = await _sheetsService.GetAllRequestsAsync(spreadsheetId, range);

        return Ok(requests);
    }

    [HttpPost("enterprise")]
    public async Task<IActionResult> CreateEnterpriseSubscription([FromBody] SubscriptionCreateDto dto)
    {
        var result = await _subscriptionService.CreateEnterpriseSubscriptionAsync(dto);
        if (!result.Success)
            return BadRequest(result);

        return Ok(result);
    }
}