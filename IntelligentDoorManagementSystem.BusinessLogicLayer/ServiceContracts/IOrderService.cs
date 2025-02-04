using BusinessLogicLayer.Models.Requests.OrderRequest;
using BusinessLogicLayer.Models.Requests.PaymentRequest;
using BusinessLogicLayer.Models.Responses.OrderResponse;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace BusinessLogicLayer.ServiceContracts

{
    public interface IOrderService : IBaseService<Order, OrderResponseModel, OrderRequestModel>
    {
        Task<BaseResponse<OrderResponseModel>> CreateOrderAsync(OrderRequestModel request);
        Task<BaseResponse<bool>> ProcessPaymentAsync(PaymentRequestModel request);
        Task<BaseResponse<List<OrderResponseModel>>> GetOrdersByUserIdAsync(Guid userId);
    }
}