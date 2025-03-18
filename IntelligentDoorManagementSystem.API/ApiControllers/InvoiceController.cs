using Microsoft.AspNetCore.Mvc;
using BusinessLogicLayer.ServiceContracts;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.InvoiceResponse;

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
                var invoiceResult = await _invoiceService.GetInvoiceByOrderIdAsync(orderId);
                if (!invoiceResult.Success || invoiceResult.Data == null)
                    return NotFound(invoiceResult.Message);

                byte[] pdfBytes = InvoicePdfGenerator.GenerateInvoicePdf(invoiceResult.Data, _env);

                return File(pdfBytes, "application/pdf", $"invoice_{invoiceResult.Data.InvoiceCode}.pdf");
            }
            catch (Exception ex)
            {
                return StatusCode(500, "Đã xảy ra lỗi khi tải hóa đơn.");
            }
        }

        [HttpGet("company")]
        public async Task<IActionResult> GetInvoicesByCompanyId([FromQuery] Guid companyId)
        {
            try
            {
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
                    ex.Message,
                    new List<string> { ex.ToString() }
                ));
            }
        }
    }
}