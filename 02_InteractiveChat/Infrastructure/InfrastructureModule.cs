using _02_InteractiveChat.Infrastructure.Langfuse;
using _02_InteractiveChat.Infrastructure.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace _02_InteractiveChat.Infrastructure;

public static class InfrastructureModule
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<DatabaseOptions>(configuration.GetSection(DatabaseOptions.SectionName));
        services.AddPersistence();
        services.AddLlmEngineeringPlatformModule(configuration);

        return services;
    }
}
