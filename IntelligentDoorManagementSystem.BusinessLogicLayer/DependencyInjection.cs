using BusinessLogicLayer.ServiceContracts;
using BusinessLogicLayer.ServiceContracts.Momo;
using BusinessLogicLayer.ServiceContracts.Vnpay;
using BusinessLogicLayer.Services;
using BusinessLogicLayer.Services.Vnpay;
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
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Services.Momo;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Validators;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Validators.AuthenticationValidator;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer.Validators.EmployeeValidator;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddBusinessLogicLayer(
            this IServiceCollection services,
            IConfiguration configuration
        )
        {
            // Sử dụng AddHttpClient để đăng ký IMomoService, không cần đăng ký AddScoped thêm
            services.AddHttpClient<IMomoService, MomoService>();

            // Register services
            services.AddScoped<IAuthService, AuthService>();
            services.AddScoped<IEmailService, EmailService>();
            services.AddScoped<ISubscriptionService, SubscriptionService>();
            services.AddScoped<ICompanyTypeService, CompanyTypeService>();
            services.AddScoped<IOrganizationService, OrganizationService>();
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

            // HttpContextAccessor - chỉ đăng ký một lần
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

            // Mappers - đăng ký AutoMapper và quét tất cả các assembly hiện có
            services.AddAutoMapper(AppDomain.CurrentDomain.GetAssemblies());

            // Distributed cache (memory)
            services.AddDistributedMemoryCache();

            return services;
        }
    }
}