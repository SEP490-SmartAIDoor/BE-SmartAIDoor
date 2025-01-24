using BusinessLogicLayer.ServiceContracts;
using BusinessLogicLayer.Services;
using BusinessLogicLayer.Validators.CompanyType;
using BusinessLogicLayer.Validators.Subscription;
using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer;

public static class DependencyInjection
{
    public static IServiceCollection AddBusinessLogicLayer(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Register services
        services.AddScoped<ISubscriptionService, SubscriptionService>();
        services.AddScoped<ICompanyTypeService, CompanyTypeService>();

        // Validators
        services.AddValidatorsFromAssemblyContaining<CreateOrUpdateSubscriptionValidator>();
        services.AddValidatorsFromAssemblyContaining<CreateOrUpdateCompanyTypeValidator>();


        // Mappers
        services.AddAutoMapper(AppDomain.CurrentDomain.GetAssemblies());

        return services;
    }
}