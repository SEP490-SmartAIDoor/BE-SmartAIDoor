using BusinessLogicLayer.Models.Requests.OrderRequest;
using BusinessLogicLayer.Models.Requests.PaymentRequest;
using BusinessLogicLayer.Models.Responses.OrderResponse;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace BusinessLogicLayer.ServiceContracts

{
    public interface IOrderService : IBaseService<Order, OrderResponseModel, OrderRequestModel>
    {
        Task<BaseResponse<List<OrderResponseModel>>> GetOrdersByUserIdAsync(Guid userId);
        Task<BaseResponse<OrderResponseModel>> GetOrderByIdAsync(Guid orderId);
        Task<BaseListResponse<OrderResponseModel>> GetPagedOrdersAsync(int pageIndex, int pageSize, string searchTerm, string orderBy, CancellationToken cancellationToken);
    }
}