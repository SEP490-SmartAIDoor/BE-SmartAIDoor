using Microsoft.AspNetCore.Http;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Vnpay;

namespace BusinessLogicLayer.ServiceContracts.Vnpay;

public interface IVnPayService
{
    Task<string> CreatePaymentUrl(PaymentInformation model, HttpContext context);
    PaymentResponse PaymentExecute(IQueryCollection collections);

}