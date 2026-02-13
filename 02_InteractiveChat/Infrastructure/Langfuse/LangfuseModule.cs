using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry.Exporter;
using OpenTelemetry.Trace;

namespace _02_InteractiveChat.Infrastructure.Langfuse;

public static class LangfuseModule
{
    public static IServiceCollection AddLlmEngineeringPlatformModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        AppContext.SetSwitch("Microsoft.SemanticKernel.Experimental.GenAI.EnableOTelDiagnosticsSensitive", true);

        var optionsSection = configuration.GetSection(LangfuseOptions.Position);
        var options = new LangfuseOptions();
        optionsSection.Bind(options);

        var langfuseBasicCredentials = Convert.ToBase64String(Encoding.ASCII.GetBytes($"{options.Pk}:{options.Sk}"));

        return services
            .Configure<LangfuseOptions>(optionsSection)
            .AddOpenTelemetry()
            .WithTracing(cfg =>
            {
                cfg.SetSampler<AlwaysOnSampler>();
                cfg.AddSource(LangfuseTracing.Source, "Microsoft.SemanticKernel*");
                cfg.AddOtlpExporter(exporterOptions =>
                {
                    exporterOptions.Endpoint = new Uri(options.OTelUrl);
                    exporterOptions.Headers = $"Authorization=Basic {langfuseBasicCredentials}";
                    exporterOptions.Protocol = OtlpExportProtocol.HttpProtobuf;
                });
            }).Services;
    }
}