using DataAccessLayer.Repositories;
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
    public IOrganizationRepository OrganizationRepository { get; }
    public ICompanyTypeRepository CompanyTypeRepository { get; }
    public ILocationRepository LocationRepository { get; }
    public IPaymentRepository PaymentRepository { get; }
    public IDeviceRepository DeviceRepository { get; }
    public IGateRepository GateRepository { get; }
    public IRoomRepository RoomRepository { get; }
    public IGateAssignmentRepository GateAssignmentRepository { get; }
    public IInvoiceRepository InvoiceRepository { get; }
    public ICompanyModelRepository CompanyModelRepository { get; }
    public IOrderRepository OrderRepository { get; }
    public IDeviceAssignmentRepository DeviceAssignmentRepository { get; }
    public IOrderSubscriptionRepository OrderSubscriptionRepository { get; }
    public IFeaturePricingRepository FeaturePricingRepository { get; }
}