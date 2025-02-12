using BusinessLogicLayer.Models.Requests.OrderRequest;
using BusinessLogicLayer.Models.Requests.PaymentRequest;
using BusinessLogicLayer.Models.Responses.OrderResponse;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace BusinessLogicLayer.ServiceContracts

{
    public interface IOrderService : IBaseService<Order, OrderResponse, OrderRequest>
    {
        Task<BaseResponse<List<OrderResponse>>> GetOrdersByUserIdAsync(Guid userId);
        Task<BaseResponse<OrderResponse>> GetOrderByIdAsync(Guid orderId);
        Task<BaseListResponse<OrderResponse>> GetPagedOrdersAsync(int pageIndex, int pageSize, string searchTerm, string orderBy, CancellationToken cancellationToken);
    }
}