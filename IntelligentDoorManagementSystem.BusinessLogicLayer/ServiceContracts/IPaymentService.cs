using BusinessLogicLayer.Models.Momo;
using BusinessLogicLayer.Models.Requests.PaymentRequest;
using Microsoft.AspNetCore.Http;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace BusinessLogicLayer.ServiceContracts;

public interface IPaymentService
{
    Task<BaseResponse<TransactionResponseModel>> HandlePaymentCallbackAsync(IQueryCollection queryParameters);
}
