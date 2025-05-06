using BusinessLogicLayer.Publisher;
using BusinessLogicLayer.ServiceContracts;
using BusinessLogicLayer.ServiceContracts.Momo;
using BusinessLogicLayer.ServiceContracts.Vnpay;
using BusinessLogicLayer.Services;
using BusinessLogicLayer.Services.Vnpay;
using BusinessLogicLayer.Validators.Company;
using BusinessLogicLayer.Validators.CompanyType;
using BusinessLogicLayer.Validators.Location;
using BusinessLogicLayer.Validators.Organization;
using BusinessLogicLayer.Validators.OrganizationMemValidator;
using BusinessLogicLayer.Validators.Subscription;
using FluentValidation;
using Hangfire;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Interfaces;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Momo;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Validators;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Validators.Authentication;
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
        services.AddHttpClient<IMomoService, MomoService>();

        // Register RabbitMQ connection service as singleton to share across all consumers
        services.AddSingleton<IRabbitMQConnectionService, RabbitMQConnectionService>();

        // Register queue services using the shared connection
        services.AddSingleton<IMessageQueueService, MessageQueueService>();
        services.AddHostedService<TrainingResultListenerService>();
        services.AddSingleton<RabbitMQPublisher>();

        services.AddMemoryCache();

        // Register services
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IEmailService, EmailService>();
        services.AddScoped<ISubscriptionService, SubscriptionService>();
        services.AddScoped<ICompanyTypeService, CompanyTypeService>();
        services.AddScoped<IOrganizationService, OrganizationService>();
        services.AddScoped<IMomoService, MomoService>();
        services.AddScoped<IOrderService, OrderService>();
        services.AddScoped<IPaymentService, PaymentService>();
        services.AddScoped<ICompanyService, CompanyService>();
        services.AddScoped<IVnPayService, VnPayService>();
        services.AddScoped<IDeviceService, DeviceService>();
        services.AddScoped<IGateService, GateService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IEmployeeScheduleService, EmployeeScheduleService>();
        services.AddScoped<IEmployeeService, EmployeeService>();
        services.AddScoped<IEmployeeFaceService, EmployeeFaceService>();
        services.AddScoped<IInvoiceService, InvoiceService>();
        services.AddScoped<IAccessLogService, AccessLogService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<ICompanyAIService, CompanyAIService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IScheduledTrainingService, ScheduledTrainingService>();
        services.AddScoped<AutoDeploymentService>();
        services.AddScoped<IOrganizationMemberService, OrganizationMemberService>();
        services.AddScoped<IRoomService, RoomService>();
        services.AddScoped<ISheetsService, GoogleSheetsService>();
        services.AddScoped<IRequestApprovalService, RequestApprovalService>();
        services.AddScoped<IFeaturePricingService, FeaturePricingService>();

        // HttpContextAccessor
        services.AddHttpContextAccessor();

        // Register CompanyAIService with Hangfire
        services.AddHangfireServer();

        // Validators
        services.AddValidatorsFromAssemblyContaining<CreateOrUpdateSubscriptionValidator>();
        services.AddValidatorsFromAssemblyContaining<CreateOrUpdateCompanyTypeValidator>();
        services.AddValidatorsFromAssemblyContaining<LoginRequestValidator>();
        services.AddValidatorsFromAssemblyContaining<SetPasswordRequestValidator>();
        services.AddValidatorsFromAssemblyContaining<CreateOrUpdateOrganizationValidator>();
        services.AddValidatorsFromAssemblyContaining<CreateOrUpdateCompanyValidator>();
        services.AddValidatorsFromAssemblyContaining<CreateOrUpdateLocationValidator>();
        services.AddValidatorsFromAssemblyContaining<CreateOrUpdateEmployeeRequestValidator>();
        services.AddValidatorsFromAssemblyContaining<SetForgotPasswordRequestValidator>();
        services.AddValidatorsFromAssemblyContaining<CreateOrganizationMemberValidator>();
        services.AddValidatorsFromAssemblyContaining<UpdateOrganizationMemberValidator>();
        services.AddValidatorsFromAssemblyContaining<RegisterRequestValidator>();

        // Mappers
        services.AddAutoMapper(AppDomain.CurrentDomain.GetAssemblies());

        // Add Http Context Accessor
        services.AddHttpContextAccessor();
        services.AddDistributedMemoryCache();
        return services;
    }
}