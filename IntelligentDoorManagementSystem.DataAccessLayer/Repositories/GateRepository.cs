using DataAccessLayer.RepositoryContracts;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Context;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Repositories;

public class GateRepository : BaseRepository<Gate>, IGateRepository
{
    private readonly ApplicationDbContext _context;

    public GateRepository(ApplicationDbContext context) : base(context)
    {
    }
}