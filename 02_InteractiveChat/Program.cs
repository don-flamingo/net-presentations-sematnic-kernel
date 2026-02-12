using _02_InteractiveChat;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Microsoft.SemanticKernel;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.Configure<LlmOptions>(
    builder.Configuration.GetSection(LlmOptions.SectionName));

builder.Services.AddSingleton<Kernel>(sp =>
{
    var settings = sp.GetRequiredService<IOptions<LlmOptions>>().Value;

    var kernelBuilder = Kernel.CreateBuilder();
    
    // Different providers are here! OpenAi, Azure, Bedrock, Gemini & others...
    kernelBuilder.AddOpenAIChatCompletion(
        modelId: settings.ModelId,
        apiKey: settings.ApiKey,
        // Keyed as Domain User Case
        serviceId: null);

    return kernelBuilder.Build();
});

builder.Services.AddSingleton<IPromptExecutionSettingsFactory, PromptExecutionSettingsFactory>();

builder.Services.AddSingleton(new UserContext
{
    FirstName = "Patryk",
    LastName = "Roguszewski",
    Email = "patryk@techhaven.com",
    ShoppingCart = []
});

builder.Services.AddSingleton<Chat>();

var host = builder.Build();

var chatService = host.Services.GetRequiredService<Chat>();
await chatService.RunAsync();