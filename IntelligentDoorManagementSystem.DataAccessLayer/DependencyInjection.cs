using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace SEP490.SmartGuardAIOfficeAccess.DataAccessLayer;

public static class DependencyInjection
{
    public static IServiceCollection AddDataAccessLayer(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // TO DO: Add Data Access Layer services into IoC container
        return services;
    }
}