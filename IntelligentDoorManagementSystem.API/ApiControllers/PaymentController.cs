using System;
using System.Security.Claims;
using System.Text.Json;
using System.Threading.Tasks;
using BusinessLogicLayer.Models.Requests.PaymentRequest;
using BusinessLogicLayer.ServiceContracts;
using BusinessLogicLayer.ServiceContracts.Momo;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities.Momo;

[Route("api/[controller]")]
[ApiController]
public class PaymentController : ControllerBase
{
    private readonly IMomoService _momoService;
    private readonly IPaymentService _paymentService;
    private readonly ILogger<PaymentController> _logger;

    public PaymentController(IMomoService momoService, IPaymentService paymentService,
        ILogger<PaymentController> logger)
    {
        _momoService = momoService;
        _paymentService = paymentService;
        _logger = logger;
    }

    [HttpPost]
    public async Task<IActionResult> CreatePayment([FromBody] OrderInfo model)
    {
        try
        {
            var response = await _momoService.CreatePaymentAsync(model);

            // 🛠 Debug: Kiểm tra giá trị response trước khi return
            Console.WriteLine($"[DEBUG] Full Momo Response: {JsonSerializer.Serialize(response)}");

            if (response == null)
            {
                return BadRequest(new { Message = "Không thể tạo thanh toán MoMo." });
            }

            return Ok(new
            {
                Message = "Tạo thanh toán thành công",
                PayUrl = response.PayUrl,
                Deeplink = response.Deeplink,
                QrCodeUrl = response.QrCodeUrl // ✅ Thêm QR code
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { Message = "Lỗi xử lý thanh toán", Error = ex.Message });
        }
    }

    [HttpGet("callback")]
    public async Task<IActionResult> ProcessPaymentCallback()
    {
        var response = await _paymentService.HandlePaymentCallbackAsync(Request.Query);
        if (!response.Success)
        {
            return BadRequest(response);
        }
        return Ok(response);
    }

}