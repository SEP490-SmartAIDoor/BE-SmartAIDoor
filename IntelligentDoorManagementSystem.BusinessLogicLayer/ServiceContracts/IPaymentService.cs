using BusinessLogicLayer.Models.Momo;
using BusinessLogicLayer.Models.Requests.PaymentRequest;
using Microsoft.AspNetCore.Http;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Vnpay;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Enums;
using PaymentRequest = BusinessLogicLayer.Models.Requests.PaymentRequest.PaymentRequest;

namespace BusinessLogicLayer.ServiceContracts;

public interface IPaymentService : IBaseService<Payment, PaymentResponse, PaymentRequest>
{
    Task<BaseResponse<TransactionResponse>> HandlePaymentCallbackAsync(IQueryCollection queryParameters);
    Task<BaseResponse<string>> RetryPaymentAsync(Guid orderId, PaymentMethod paymentMethod);
    Task<BaseResponse<List<PaymentResponse>>> GetPaymentsByUserIdAsync(Guid userId);
    Task<BaseResponse<List<PaymentResponse>>> GetPaymentsByOrderIdAsync(Guid orderId);
    Task<BaseResponse<PaymentResponse>> GetPaymentByIdAsync(Guid paymentId);
    Task<BaseListResponse<PaymentResponse>> GetPagedPaymentsAsync(int pageIndex, int pageSize, string searchTerm, string orderBy, CancellationToken cancellationToken);
}
