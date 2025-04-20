using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.InvoiceResponse;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace BusinessLogicLayer.ServiceContracts
{
    public interface IInvoiceService
    {
        Task<BaseResponse<InvoiceResponse>> GetInvoiceByIdAsync(Guid invoiceId);

        Task<BaseResponse<InvoiceResponse>> GetInvoiceByOrderIdAsync(Guid orderId);

        Task<BaseResponse<List<InvoiceResponse>>> GetInvoicesByCompanyIdAsync(Guid companyId);
    }
}