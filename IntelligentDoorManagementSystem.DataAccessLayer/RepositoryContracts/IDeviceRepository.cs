using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.RepositoryContracts.Interfaces;

namespace DataAccessLayer.RepositoryContracts;

public interface IDeviceRepository : IBaseRepository<Device>
{
    Task<int> CountAsync();
}