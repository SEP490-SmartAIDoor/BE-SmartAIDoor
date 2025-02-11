using BusinessLogicLayer.Models.Momo;
using Microsoft.AspNetCore.Http;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities.Momo;

namespace BusinessLogicLayer.ServiceContracts.Momo;

public interface IMomoService
{
    Task<MomoCreatePaymentResponse> CreatePaymentAsync(OrderInfo model);
    MomoExecuteResponse PaymentExecuteAsync(IQueryCollection collection);
}