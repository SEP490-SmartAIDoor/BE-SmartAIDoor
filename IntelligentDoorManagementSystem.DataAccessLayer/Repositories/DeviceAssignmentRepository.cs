using DataAccessLayer.RepositoryContracts;
using Microsoft.EntityFrameworkCore;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Context;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Repositories;

namespace DataAccessLayer.Repositories;

public class DeviceAssignmentRepository : BaseRepository<DeviceAssignment>, IDeviceAssignmentRepository
{
    private readonly ApplicationDbContext _context;

    public DeviceAssignmentRepository(ApplicationDbContext context) : base(context)
    {
        _context = context;
    }
    public async Task<int> CountAsync()
    {
        return await _context.DeviceAssignments.CountAsync();
    }
}