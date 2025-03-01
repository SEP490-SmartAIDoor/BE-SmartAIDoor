using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using BusinessLogicLayer.ServiceContracts;
using BusinessLogicLayer.ServiceContracts.Momo;
using BusinessLogicLayer.ServiceContracts.Vnpay;
using Microsoft.AspNetCore.Authorization;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Vnpay;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;

[Route("api/payments")]
[ApiController]
public class PaymentController : ControllerBase
{
    private readonly IMomoService _momoService;
    private readonly IPaymentService _paymentService;
    private readonly IVnPayService _vnPayService;
    private readonly ILogger<PaymentController> _logger;

    public PaymentController(
        IMomoService momoService,
        IPaymentService paymentService,
        IVnPayService vnPayService,
        ILogger<PaymentController> logger)
    {
        _momoService = momoService;
        _paymentService = paymentService;
        _vnPayService = vnPayService;
        _logger = logger;
    }

    [HttpPost("momo")]
    [Authorize(Roles = "CUSTOMER")]
    public async Task<IActionResult> CreateMomoPayment([FromBody] MomoPaymentRequest model)
    {
        try
        {
            var paymentUrl = await _momoService.CreatePaymentAsync(model);

            return Ok(new { PaymentUrl = paymentUrl });
        }
        catch (Exception ex)
        {
            return BadRequest(new { Message = "Không thể tạo thanh toán MoMo.", Error = ex.Message });
        }
    }


    [HttpGet("callback")]
    public async Task<IActionResult> ProcessPaymentCallback()
    {
        try
        {
            var response = await _paymentService.HandlePaymentCallbackAsync(Request.Query);

            if (!response.Success)
            {
                return BadRequest(response);
            }

            return Ok(response);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { Message = "Lỗi xử lý callback", Error = ex.Message });
        }
    }

    [HttpPost("vnpay")]
    [Authorize(Roles = "CUSTOMER")]
    public async Task<IActionResult> CreateVnpayPayment([FromBody] VnpayPaymentRequest model)
    {
        var url = await _vnPayService.CreatePaymentUrl(model, HttpContext);

        if (string.IsNullOrEmpty(url))
        {
            return BadRequest(new { Message = "Không thể tạo thanh toán VnPay." });
        }

        return Ok(new { PaymentUrl = url });
    }

    [HttpPost("retry/{orderId}")]
    public async Task<ActionResult<BaseResponse<string>>> RetryPayment(Guid orderId,
        [FromQuery] PaymentMethod paymentMethod)
    {
        var response = await _paymentService.RetryPaymentAsync(orderId, paymentMethod);
        if (!response.Success)
            return BadRequest(response);

        return Ok(response);
    }
}