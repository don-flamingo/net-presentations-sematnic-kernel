using _03_AgenticChat.Infrastructure.Langfuse;
using _03_AgenticChat.Infrastructure.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace _03_AgenticChat.Infrastructure;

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
