using DataAccessLayer.RepositoryContracts;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Context;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Repositories;

namespace DataAccessLayer.Repositories;

public class AccessLogRepository : BaseRepository<AccessLog>, IAccessLogRepository
{
    private readonly ApplicationDbContext _context;

    public AccessLogRepository(ApplicationDbContext context) : base(context)
    {
        _context = context;
    }
}