using Microsoft.AspNetCore.Mvc;
using BusinessLogicLayer.ServiceContracts;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.InvoiceResponse;
using System.Diagnostics;

namespace IntelligentDoorManagementSystem.API.ApiControllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class InvoiceController : ControllerBase
    {
        private readonly IInvoiceService _invoiceService;
        private readonly ILogger<InvoiceController> _logger;
        private readonly IWebHostEnvironment _env;

        public InvoiceController(
            IInvoiceService invoiceService,
            ILogger<InvoiceController> logger,
            IWebHostEnvironment env)
        {
            _invoiceService = invoiceService;
            _logger = logger;
            _env = env;
        }

        [HttpGet]
        public async Task<IActionResult> DownloadInvoice([FromQuery] Guid orderId)
        {
            try
            {
                var stopwatch = Stopwatch.StartNew();

                var invoiceResult = await _invoiceService.GetInvoiceByOrderIdAsync(orderId);
                if (!invoiceResult.Success || invoiceResult.Data == null)
                {
                    return NotFound(new { message = invoiceResult.Message });
                }

                byte[] pdfBytes = InvoicePdfGenerator.GenerateInvoicePdf(invoiceResult.Data, _env);

                stopwatch.Stop();

                string fileName = $"invoice_{Uri.EscapeDataString(invoiceResult.Data.InvoiceCode)}.pdf";

                Response.Headers.Append("Content-Disposition", $"attachment; filename=\"{fileName}\"");

                return File(pdfBytes, "application/pdf", fileName);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Đã xảy ra lỗi khi tải hóa đơn.", error = ex.Message });
            }
        }

        [HttpGet("company")]
        public async Task<IActionResult> GetInvoicesByCompanyId([FromQuery] Guid companyId)
        {
            try
            {
                if (companyId == Guid.Empty)
                {
                    return BadRequest(new { message = "CompanyId không hợp lệ" });
                }

                var invoicesResult = await _invoiceService.GetInvoicesByCompanyIdAsync(companyId);

                if (!invoicesResult.Success)
                {
                    return BadRequest(invoicesResult);
                }

                return Ok(invoicesResult);
            }
            catch (Exception ex)
            {
                return BadRequest(BaseResponse<List<InvoiceResponse>>.ErrorResult(
                    "Đã xảy ra lỗi khi lấy danh sách hóa đơn",
                    new List<string> { ex.Message }
                ));
            }
        }

        [HttpGet("{invoiceId}")]
        public async Task<IActionResult> GetInvoiceById(Guid invoiceId)
        {
            try
            {
                if (invoiceId == Guid.Empty)
                {
                    return BadRequest(new { message = "InvoiceId không hợp lệ" });
                }

                var invoiceResult = await _invoiceService.GetInvoiceByIdAsync(invoiceId);

                if (!invoiceResult.Success || invoiceResult.Data == null)
                {
                    return NotFound(new { message = invoiceResult.Message });
                }

                return Ok(invoiceResult);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Đã xảy ra lỗi khi lấy thông tin hóa đơn", error = ex.Message });
            }
        }
    }
}