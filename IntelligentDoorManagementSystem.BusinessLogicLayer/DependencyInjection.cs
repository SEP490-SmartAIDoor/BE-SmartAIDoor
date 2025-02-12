using BusinessLogicLayer.ServiceContracts;
using BusinessLogicLayer.Services;
using BusinessLogicLayer.Validators.Company;
using BusinessLogicLayer.Validators.CompanyType;
using BusinessLogicLayer.Validators.Location;
using BusinessLogicLayer.Validators.Organization;
using BusinessLogicLayer.Validators.Subscription;
using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Validators.AuthenticationValidator;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Validators.EmployeeValidator;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer;

public static class DependencyInjection
{
    public static IServiceCollection AddBusinessLogicLayer(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        // Register services
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IEmailService, EmailService>();
        services.AddScoped<ISubscriptionService, SubscriptionService>();
        services.AddScoped<ICompanyTypeService, CompanyTypeService>();
        services.AddScoped<IOrganizationService, OrganizationService>();
        services.AddScoped<ICompanyService, CompanyService>();
        services.AddScoped<IDeviceService, DeviceService>();
        services.AddScoped<IGateService, GateService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IEmployeeService, EmployeeService>();

        // HttpContextAccessor
        services.AddHttpContextAccessor();

        // Validators
        services.AddValidatorsFromAssemblyContaining<CreateOrUpdateSubscriptionValidator>();
        services.AddValidatorsFromAssemblyContaining<CreateOrUpdateCompanyTypeValidator>();
        services.AddValidatorsFromAssemblyContaining<LoginRequestValidator>();
        services.AddValidatorsFromAssemblyContaining<SetPasswordRequestValidator>();
        services.AddValidatorsFromAssemblyContaining<CreateOrUpdateOrganizationValidator>();
        services.AddValidatorsFromAssemblyContaining<CreateOrUpdateCompanyValidator>();
        services.AddValidatorsFromAssemblyContaining<CreateOrUpdateLocationValidator>();
        services.AddValidatorsFromAssemblyContaining<CreateOrUpdateEmployeeRequestValidator>();

        // Mappers
        services.AddAutoMapper(AppDomain.CurrentDomain.GetAssemblies());

        // Add Http Context Accessor
        services.AddHttpContextAccessor();

        return services;
    }
}
