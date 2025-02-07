using BusinessLogicLayer.Models.Momo;
using BusinessLogicLayer.Models.Requests.PaymentRequest;
using Microsoft.AspNetCore.Http;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Vnpay;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace BusinessLogicLayer.ServiceContracts;

public interface IPaymentService : IBaseService<Payment, PaymentResponseModel, PaymentRequestModel>
{
    Task<BaseResponse<TransactionResponseModel>> HandlePaymentCallbackAsync(IQueryCollection queryParameters);
    Task<BaseResponse<List<PaymentResponseModel>>> GetPaymentsByUserIdAsync(Guid userId);
    Task<BaseResponse<List<PaymentResponseModel>>> GetPaymentsByOrderIdAsync(Guid orderId);
    Task<BaseResponse<PaymentResponseModel>> GetPaymentByIdAsync(Guid paymentId);
    Task<BaseListResponse<PaymentResponseModel>> GetPagedPaymentsAsync(int pageIndex, int pageSize, string searchTerm, string orderBy, CancellationToken cancellationToken);
}
