using DataAccessLayer.Repositories.CompanyTypeRepo;
using DataAccessLayer.Repositories.SubscriptionRepo;
using DataAccessLayer.RepositoryContracts.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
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
        // TO DO: Add Data Access Layer services into IoC container
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<ISubscriptionRepository, SubscriptionRepository>();
        services.AddScoped<ICompanyTypeRepository, CompanyTypeRepository>();

        return services;
    }
}