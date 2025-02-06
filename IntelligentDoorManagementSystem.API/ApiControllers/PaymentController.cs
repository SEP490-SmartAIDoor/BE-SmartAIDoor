using System.Text.Json;
using BusinessLogicLayer.ServiceContracts;
using BusinessLogicLayer.ServiceContracts.Momo;
using BusinessLogicLayer.ServiceContracts.Vnpay;
using Microsoft.AspNetCore.Mvc;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Vnpay;

[Route("api/[controller]")]
[ApiController]
public class PaymentController : ControllerBase
{
    private readonly IMomoService _momoService;
    private readonly IPaymentService _paymentService;
    private readonly IVnPayService _vnPayService;
    private readonly ILogger<PaymentController> _logger;

    public PaymentController(IMomoService momoService, IPaymentService paymentService,
        IVnPayService vnPayService, ILogger<PaymentController> logger)
    {
        _momoService = momoService;
        _paymentService = paymentService;
        _vnPayService = vnPayService;
        _logger = logger;
    }

    [HttpPost("momo")]
    public async Task<IActionResult> CreateMomoPayment([FromBody] OrderInfo model)
    {
        try
        {
            var response = await _momoService.CreatePaymentAsync(model);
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
                QrCodeUrl = response.QrCodeUrl
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { Message = "Lỗi xử lý thanh toán", Error = ex.Message });
        }
    }

    [HttpGet]
    public async Task<IActionResult> ProcessMomoPaymentCallback()
    {
        var response = await _paymentService.HandlePaymentCallbackAsync(Request.Query);
        if (!response.Success)
        {
            return BadRequest(response);
        }

        return Ok(response);
    }

    [HttpPost("vnpay")]
    public async Task<IActionResult> CreateVnpayPayment([FromBody] PaymentInformationModel model)
    {
        var url = await _vnPayService.CreatePaymentUrl(model, HttpContext); // ✅ Await here
        _logger.LogInformation($"[DEBUG] VnPay Payment URL: {url}");
        return Redirect(url);
    }
    
    // [HttpGet("vnpay")]
    // public IActionResult ProcessVnpayPaymentCallback()
    // {
    //     var response = _vnPayService.PaymentExecute(Request.Query);
    //     return new JsonResult(response);
    // }   
}