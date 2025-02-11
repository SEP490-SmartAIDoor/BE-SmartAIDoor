using DataAccessLayer.RepositoryContracts;
using Microsoft.EntityFrameworkCore;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Context;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Repositories;

namespace DataAccessLayer.Repositories.TransactionRepo;

public class TransactionRepository : BaseRepository<Transaction>, ITransactionRepository
{
    private readonly ApplicationDbContext _context;

    public TransactionRepository(ApplicationDbContext context)
        : base(context)
    {
        _context = context;
    }
    public async Task<List<Transaction>> GetTransactionsByUserIdAsync(Guid userId)
    {
        return await _context.Transactions
            .Where(t => t.UserID == userId)
            .ToListAsync();
    }
    public async Task<List<Transaction>> GetTransactionsByOrderIdAsync(Guid orderId)
    {
        return await _context.Transactions
            .Where(t => t.OrderId == orderId)
            .ToListAsync();
    }
}