using DataAccessLayer.Repositories;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Context;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Repositories;

namespace DataAccessLayer.RepositoryContracts;

public class FeaturePricingRepository : BaseRepository<FeaturePricing>, IFeaturePricingRepository
{
    private readonly ApplicationDbContext _context;

    public FeaturePricingRepository(ApplicationDbContext context) : base(context)
    {
    }
}