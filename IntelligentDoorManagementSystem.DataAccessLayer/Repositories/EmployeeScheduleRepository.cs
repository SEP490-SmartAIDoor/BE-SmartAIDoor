using DataAccessLayer.RepositoryContracts;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Context;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Repositories;

namespace DataAccessLayer.Repositories;

public class EmployeeScheduleRepository : BaseRepository<EmployeeSchedule>, IEmployeeScheduleRepository
{
    private readonly ApplicationDbContext _context;

    public EmployeeScheduleRepository(ApplicationDbContext context) : base(context)
    {
    }
}