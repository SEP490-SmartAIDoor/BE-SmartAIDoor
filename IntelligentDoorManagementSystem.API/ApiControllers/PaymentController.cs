using System;
using System.Threading.Tasks;
using BusinessLogicLayer.ServiceContracts.Momo;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models;

[Route("api/[controller]")]
[ApiController]
public class MomoController : ControllerBase
{
    private readonly IMomoService _momoService;

    public MomoController(IMomoService momoService)
    {
        _momoService = momoService;
    }

    /// <summary>
    /// Tạo đơn hàng và lấy link thanh toán MoMo
    /// </summary>
    [HttpPost("create-payment")]
    public async Task<IActionResult> CreatePayment([FromBody] OrderInfo model)
    {
        try
        {
            var response = await _momoService.CreatePaymentAsync(model);
            if (response == null)
            {
                return BadRequest(new { Message = "Không thể tạo thanh toán MoMo." });
            }

            return Ok(new
            {
                Message = "Tạo thanh toán thành công",
                PayUrl = response.PayUrl,
                Deeplink = response.Deeplink
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { Message = "Lỗi xử lý thanh toán", Error = ex.Message });
        }
    }

    /// <summary>
    /// Xử lý phản hồi thanh toán từ MoMo
    /// </summary>
    [HttpGet("payment-callback")]
    public IActionResult PaymentCallback()
    {
        try
        {
            var paymentResponse = _momoService.PaymentExecuteAsync(Request.Query);
            return Ok(new
            {
                Message = "Xác nhận thanh toán thành công",
                OrderId = paymentResponse.OrderId,
                Amount = paymentResponse.Amount,
                OrderInfo = paymentResponse.OrderInfo
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { Message = "Lỗi xử lý callback", Error = ex.Message });
        }
    }
}