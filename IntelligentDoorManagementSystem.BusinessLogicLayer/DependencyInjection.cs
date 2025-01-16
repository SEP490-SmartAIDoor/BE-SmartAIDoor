using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer;

public static class DependencyInjection
{
    public static IServiceCollection AddBusinessLogicLayer(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // TO DO: Add Business Logic Layer services into IoC container
        return services;
    }
}