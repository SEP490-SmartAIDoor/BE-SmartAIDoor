using BusinessLogicLayer.Models.Requests.InvoiceRequest;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.InvoiceResponse;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace BusinessLogicLayer.ServiceContracts
{
    public interface IInvoiceService
    {
        Task<BaseResponse<InvoiceResponse>> GetInvoiceByOrderIdAsync(Guid orderId);
        Task<BaseResponse<List<InvoiceResponse>>> GetInvoicesByCompanyIdAsync(Guid companyId);
    }
}