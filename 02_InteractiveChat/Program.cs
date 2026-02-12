using _02_InteractiveChat;
using _02_InteractiveChat.Domain;
using _02_InteractiveChat.Infrastructure;
using _02_InteractiveChat.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Microsoft.SemanticKernel;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.Configure<LlmOptions>(
    builder.Configuration.GetSection(LlmOptions.SectionName));

builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddScoped(sp =>
{
    var db = sp.GetRequiredService<TechShopDbContext>();
    return db.Users.First();
});

builder.Services.AddScoped<TechShopPlugin>();

builder.Services.AddSingleton<IPromptExecutionSettingsFactory, PromptExecutionSettingsFactory>();

builder.Services.AddScoped(sp =>
{
    var settings = sp.GetRequiredService<IOptions<LlmOptions>>().Value;

    var kernelBuilder = Kernel.CreateBuilder();

    kernelBuilder.AddOpenAIChatCompletion(
        modelId: settings.ModelId,
        apiKey: settings.ApiKey);

    var kernel = kernelBuilder.Build();

    kernel.Plugins.AddFromType<TechShopPlugin>("TechShop", sp);

    return kernel;
});

builder.Services.AddScoped<Chat>();

var host = builder.Build();

// Auto-migrate and seed
using (var initScope = host.Services.CreateScope())
{
    var initializer = initScope.ServiceProvider.GetRequiredService<DatabaseInitializer>();
    await initializer.InitializeAsync();
}

using var scope = host.Services.CreateScope();
var chat = scope.ServiceProvider.GetRequiredService<Chat>();
await chat.RunAsync();

// --- Original Program.cs (before persistence) ---
// var builder = Host.CreateApplicationBuilder(args);
//
// builder.Services.Configure<LlmOptions>(
//     builder.Configuration.GetSection(LlmOptions.SectionName));
//
// builder.Services.AddScoped(_ => new UserContext
// {
//     FirstName = "Patryk",
//     LastName = "Roguszewski",
//     Email = "patryk@techhaven.com",
//     ShoppingCart = []
// });
//
// builder.Services.AddScoped<TechShopPlugin>();
//
// builder.Services.AddSingleton<IPromptExecutionSettingsFactory, PromptExecutionSettingsFactory>();
//
// builder.Services.AddScoped(sp =>
// {
//     var settings = sp.GetRequiredService<IOptions<LlmOptions>>().Value;
//     var kernelBuilder = Kernel.CreateBuilder();
//     kernelBuilder.AddOpenAIChatCompletion(
//         modelId: settings.ModelId,
//         apiKey: settings.ApiKey);
//     var kernel = kernelBuilder.Build();
//     kernel.Plugins.AddFromType<TechShopPlugin>("TechShop", sp);
//     return kernel;
// });
//
// builder.Services.AddScoped<Chat>();
//
// var host = builder.Build();
//
// using var scope = host.Services.CreateScope();
// var chat = scope.ServiceProvider.GetRequiredService<Chat>();
// await chat.RunAsync();
