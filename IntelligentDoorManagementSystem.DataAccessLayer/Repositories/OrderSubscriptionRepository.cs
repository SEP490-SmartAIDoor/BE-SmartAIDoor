using DataAccessLayer.RepositoryContracts;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Context;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Repositories;

namespace DataAccessLayer.Repositories;

public class OrderSubscriptionRepository : BaseRepository<OrderSubscription>, IOrderSubscriptionRepository
{
    private readonly ApplicationDbContext _context;

    public OrderSubscriptionRepository(ApplicationDbContext context) : base(context)
    {
    }
}