using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.RepositoryContracts.Interfaces;

public interface IRoleRepository : IBaseRepository<Role>
{
    Task<Role> GetRoleByNameAsync(string roleName);
}
