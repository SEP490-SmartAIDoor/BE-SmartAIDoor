using DataAccessLayer.RepositoryContracts;
using DataAccessLayer.RepositoryContracts.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.RepositoryContracts.Interfaces;

namespace SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks.Interfaces;

public interface IUnitOfWork : IBaseUnitOfWork
{
    public IUserRepository UserRepository { get; }
    public IRoleRepository RoleRepository { get; }
    public IUserRoleRepository UserRoleRepository { get; }
    public IRefreshTokenRepository RefreshTokenRepository { get; }
    public ICompanyRepository CompanyRepository { get; }
    public ISubscriptionRepository SubscriptionRepository { get; }
    public ICompanyTypeRepository CompanyTypeRepository { get; }
    public ILocationRepository LocationRepository { get; }
    public IPaymentRepository PaymentRepository { get; }
}
