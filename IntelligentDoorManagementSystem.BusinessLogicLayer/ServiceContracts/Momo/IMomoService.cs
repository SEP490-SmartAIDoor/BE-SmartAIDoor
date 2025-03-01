using BusinessLogicLayer.Models.Momo;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities.Momo;

namespace BusinessLogicLayer.ServiceContracts.Momo;

public interface IMomoService
{
    //Task<MomoCreatePaymentResponse> CreatePaymentAsync(MomoPaymentRequest model);
    Task<string> CreatePaymentAsync(MomoPaymentRequest model);
    MomoExecuteResponse PaymentExecuteAsync(IQueryCollection collection);
}