using DataAccessLayer.Repositories;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.RepositoryContracts.Interfaces;

namespace DataAccessLayer.RepositoryContracts;

public interface IDeviceAssignmentRepository : IBaseRepository<DeviceAssignment>
{
    Task<int> CountAsync();
}