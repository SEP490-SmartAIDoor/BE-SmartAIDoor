using DataAccessLayer.RepositoryContracts;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Context;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Repositories;

namespace DataAccessLayer.Repositories;

public class GateAssignmentRepository : BaseRepository<GateAssignment>, IGateAssignmentRepository
{
    private readonly ApplicationDbContext _context;

    public GateAssignmentRepository(ApplicationDbContext context) : base(context)
    {
    }
}