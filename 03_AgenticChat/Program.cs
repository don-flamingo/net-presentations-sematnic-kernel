using _03_AgenticChat;
using _03_AgenticChat.Agents;
using _03_AgenticChat.Infrastructure;
using _03_AgenticChat.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.Configure<LlmOptions>(
    builder.Configuration.GetSection(LlmOptions.SectionName));

builder.Logging.AddConsole();

builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddScoped<StockPlugin>();
builder.Services.AddScoped<SalesPlugin>();
builder.Services.AddScoped<SupportPlugin>();

builder.Services.AddScoped<AgentOrchestrationFactory>();

builder.Services.AddScoped<Chat>();

var host = builder.Build();
await host.StartAsync();

// Auto-migrate and seed
using (var initScope = host.Services.CreateScope())
{
    var initializer = initScope.ServiceProvider.GetRequiredService<DatabaseInitializer>();
    await initializer.InitializeAsync();
}

using var scope = host.Services.CreateScope();
var chat = scope.ServiceProvider.GetRequiredService<Chat>();
await chat.RunAsync();

await host.StopAsync();
