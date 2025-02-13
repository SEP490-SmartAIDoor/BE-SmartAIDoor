using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.RepositoryContracts.Interfaces;

namespace DataAccessLayer.RepositoryContracts
{
    public interface IOrderRepository : IBaseRepository<Order>
    {
        Task<IList<Order>> GetOrdersByUserIdAsync(Guid userId);
    }
}