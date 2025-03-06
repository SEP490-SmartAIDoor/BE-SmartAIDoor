using BusinessLogicLayer.Models.Requests.InvoiceRequest;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.InvoiceResponse;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace BusinessLogicLayer.ServiceContracts
{
    public interface IInvoiceService : IBaseService<Invoice, InvoiceResponse, InvoiceRequest>
    {
        Task<BaseResponse<InvoiceResponse>> GetInvoiceByOrderIdAsync(Guid orderId);
    }
}