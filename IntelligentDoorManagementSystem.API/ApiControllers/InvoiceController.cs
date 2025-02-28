using Microsoft.AspNetCore.Mvc;
using BusinessLogicLayer.ServiceContracts;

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

        [HttpGet("download")]
        public async Task<IActionResult> DownloadInvoice([FromQuery] Guid orderId)
        {
            try
            {
                var invoiceResult = await _invoiceService.GetInvoiceByOrderIdAsync(orderId);
                if (!invoiceResult.Success || invoiceResult.Data == null)
                    return NotFound(invoiceResult.Message);

                // Gọi hàm tạo PDF, không cần TeamLogoUrl
                byte[] pdfBytes = InvoicePdfGenerator.GenerateInvoicePdf(invoiceResult.Data, _env);

                // Trả về file PDF
                return File(pdfBytes, "application/pdf", $"invoice_{invoiceResult.Data.InvoiceCode}.pdf");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi download hóa đơn cho OrderId: {OrderId}", orderId);
                return StatusCode(500, "Đã xảy ra lỗi khi tải hóa đơn.");
            }
        }
    }

}
