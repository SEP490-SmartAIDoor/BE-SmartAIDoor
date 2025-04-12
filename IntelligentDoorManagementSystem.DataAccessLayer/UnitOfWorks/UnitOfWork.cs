using DataAccessLayer.Repositories;
using DataAccessLayer.RepositoryContracts;
using DataAccessLayer.RepositoryContracts.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Context;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.RepositoryContracts.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks.Interfaces;

namespace SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks;

public class UnitOfWork : BaseUnitOfWork<ApplicationDbContext>, IUnitOfWork
{
    public UnitOfWork(ApplicationDbContext context, IServiceProvider serviceProvider)
        : base(context, serviceProvider)
    {
    }

    public IOrderRepository OrderRepository => GetRepository<IOrderRepository>();
    public IUserRepository UserRepository => GetRepository<IUserRepository>();
    public IRoleRepository RoleRepository => GetRepository<IRoleRepository>();
    public IUserRoleRepository UserRoleRepository => GetRepository<IUserRoleRepository>();
    public IRefreshTokenRepository RefreshTokenRepository => GetRepository<IRefreshTokenRepository>();
    public ISubscriptionRepository SubscriptionRepository => GetRepository<ISubscriptionRepository>();
    public ICompanyTypeRepository CompanyTypeRepository => GetRepository<ICompanyTypeRepository>();
    public IOrganizationRepository OrganizationRepository => GetRepository<IOrganizationRepository>();
    public IPaymentRepository PaymentRepository => GetRepository<IPaymentRepository>();
    public ILocationRepository LocationRepository => GetRepository<ILocationRepository>();
    public ICompanyRepository CompanyRepository => GetRepository<ICompanyRepository>();
    public IDeviceRepository DeviceRepository => GetRepository<IDeviceRepository>();
    public IDeviceAssignmentRepository DeviceAssignmentRepository => GetRepository<IDeviceAssignmentRepository>();
    public IGateRepository GateRepository => GetRepository<IGateRepository>();
    public IRoomRepository RoomRepository => GetRepository<IRoomRepository>();
    public IGateAssignmentRepository GateAssignmentRepository => GetRepository<IGateAssignmentRepository>();
    public IEmployeeScheduleRepository EmployeeScheduleRepository => GetRepository<IEmployeeScheduleRepository>();
    public IEmployeeRepository EmployeeRepository => GetRepository<IEmployeeRepository>();
    public IInvoiceRepository InvoiceRepository => GetRepository<IInvoiceRepository>();
    public IAccessLogRepository AccessLogRepository => GetRepository<IAccessLogRepository>();
    public ICompanyModelRepository CompanyModelRepository => GetRepository<ICompanyModelRepository>();
    public IOrderSubscriptionRepository OrderSubscriptionRepository => GetRepository<IOrderSubscriptionRepository>();
    public IFeaturePricingRepository FeaturePricingRepository => GetRepository<IFeaturePricingRepository>();
}