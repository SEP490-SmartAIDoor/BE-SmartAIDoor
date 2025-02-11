using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.RepositoryContracts.Interfaces;

namespace DataAccessLayer.RepositoryContracts;

public interface ITransactionRepository : IBaseRepository<Transaction>
{
    Task<List<Transaction>> GetTransactionsByUserIdAsync(Guid userId);
    Task<List<Transaction>> GetTransactionsByOrderIdAsync(Guid orderId);
}