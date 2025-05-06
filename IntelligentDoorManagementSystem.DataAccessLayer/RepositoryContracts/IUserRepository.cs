using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;

namespace SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.RepositoryContracts.Interfaces;

public interface IUserRepository : IBaseRepository<ApplicationUser>
{
    Task<ApplicationUser> GetUserByEmailAsync(string email);
    Task<bool> PhoneExistsAsync(string phoneNumber);
}