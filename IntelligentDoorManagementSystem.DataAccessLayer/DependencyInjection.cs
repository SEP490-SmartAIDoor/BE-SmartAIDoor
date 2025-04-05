using DataAccessLayer.Repositories;
using DataAccessLayer.Repositories.CompanyModelRepo;
using DataAccessLayer.Repositories.CompanyRepo;
using DataAccessLayer.Repositories.CompanyTypeRepo;
using DataAccessLayer.Repositories.EmployeeFaceRepo;
using DataAccessLayer.Repositories.InvoiceRepo;
using DataAccessLayer.Repositories.LocationRepo;
using DataAccessLayer.Repositories.OrderRepo;
using DataAccessLayer.Repositories.OrganizationMemberRepo;
using DataAccessLayer.Repositories.OrganizationRepo;
using DataAccessLayer.Repositories.PaymentRepo;
using DataAccessLayer.Repositories.SubscriptionRepo;
using DataAccessLayer.RepositoryContracts;
using DataAccessLayer.RepositoryContracts.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Repositories;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.RepositoryContracts.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.UnitOfWorks.Interfaces;

namespace SEP490.SmartGuardAIOfficeAccess.DataAccessLayer;

public static class DependencyInjection
{
    public static IServiceCollection AddDataAccessLayer(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRoleRepository, RoleRepository>();
        services.AddScoped<IUserRoleRepository, UserRoleRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<ISubscriptionRepository, SubscriptionRepository>();
        services.AddScoped<ICompanyTypeRepository, CompanyTypeRepository>();
        services.AddScoped<IOrganizationRepository, OrganizationRepository>();
        services.AddScoped<IPaymentRepository, PaymentRepository>();
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<ICompanyRepository, CompanyRepository>();
        services.AddScoped<ILocationRepository, LocationRepository>();
        services.AddScoped<IDeviceRepository, DeviceRepository>();
        services.AddScoped<IGateRepository, GateRepository>();
        services.AddScoped<IRoomRepository, RoomRepository>();
        services.AddScoped<IGateAssignmentRepository, GateAssignmentRepository>();
        services.AddScoped<IEmployeeScheduleRepository, EmployeeScheduleRepository>();
        services.AddScoped<IEmployeeRepository, EmployeeRepository>();
        services.AddScoped<IAccessLogRepository, AccessLogRepository>();
        services.AddScoped<IEmployeeFaceRepository, EmployeeFaceRepository>();
        services.AddScoped<ICompanyModelRepository, CompanyModelRepository>();
        services.AddScoped<IInvoiceRepository, InvoiceRepository>();
        services.AddScoped<IDeviceAssignmentRepository, DeviceAssignmentRepository>();
        services.AddScoped<IOrderSubscriptionRepository, OrderSubscriptionRepository>();
        services.AddScoped<IOrganizationMemberRepository, OrganizationMemberRepository>();
        services.AddScoped<IFeaturePricingRepository, FeaturePricingRepository>();
        return services;
    }
}