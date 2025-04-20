using BusinessLogicLayer.Models.Requests.OrderRequest;
using BusinessLogicLayer.Models.Responses.OrderResponse;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace BusinessLogicLayer.ServiceContracts
{
    public interface IOrderService : IBaseService<Order, OrderResponse, OrderRequest>
    {
        Task<BaseResponse<List<OrderResponse>>> GetOrdersByUserIdAsync(Guid userId);
        Task<BaseResponse<OrderResponse>> GetOrderByIdAsync(Guid orderId);

        Task<BaseListResponse<OrderResponse>> GetPagedOrdersAsync(int pageIndex, int pageSize, string searchTerm,
            string orderBy, CancellationToken cancellationToken);

        Task<BaseListResponse<SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.UserResponse.
            OrderResponse>> GetOrders(int pageNumber, int pageSize, string sortBy, string sortDirection,
            string searchTerm);

        Task<BaseResponse<
                SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.UserResponse.OrderResponse>>
            GetOrderDetails(Guid id);

        Task<BaseListResponse<SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Models.Responses.UserResponse.
            OrderResponse>> GetOrdersbyUser(
            int pageNumber,
            int pageSize,
            string sortBy,
            string sortDirection,
            string searchTerm,
            CancellationToken cancellationToken = default);

        Task<BaseResponse<OrderResponse>> CreateOrderAsync(OrderRequest request);
    }
}