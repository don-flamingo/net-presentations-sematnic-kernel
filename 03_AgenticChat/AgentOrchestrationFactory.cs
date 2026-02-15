using _03_AgenticChat.Agents;
using _03_AgenticChat.Domain;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Agents.Orchestration;
using Microsoft.SemanticKernel.Agents.Orchestration.Handoff;
using Microsoft.SemanticKernel.ChatCompletion;

namespace _03_AgenticChat;

public class AgentOrchestrationFactory(
    IOptions<LlmOptions> llmOptions,
    IServiceProvider serviceProvider,
    ILoggerFactory loggerFactory)
{
    public (HandoffOrchestration<ChatHistory, string> Orchestration, IChatCompletionService ChatService) Create(
        User user,
        OrchestrationStreamingCallback streamingCallback,
        IAutoFunctionInvocationFilter functionFilter)
    {
        var settings = llmOptions.Value;

        // Build base kernel once — agents clone it
        var baseKernel = BuildBaseKernel(settings, loggerFactory);
        var chatService = baseKernel.GetRequiredService<IChatCompletionService>();

        // Set user context on base kernel (clones inherit Data)
        baseKernel.Data[KernelDataKeys.User] = user;

        // Add function invocation filter to base kernel (clones inherit filters)
        baseKernel.AutoFunctionInvocationFilters.Add(functionFilter);

        // Create agents — each clones the base kernel and registers its own plugin
        var triageAgent = TriageAgent.Create(baseKernel);
        var stockAgent = StockAgent.Create(baseKernel, serviceProvider);
        var salesAgent = SalesAgent.Create(baseKernel, serviceProvider);
        var supportAgent = SupportAgent.Create(baseKernel, serviceProvider);

        // Define handoff routing
        var handoffs = OrchestrationHandoffs.StartWith(triageAgent)
            .Add(triageAgent, stockAgent, "Hand off to Stock for product browsing, search, details, and recommendations.")
            .Add(triageAgent, salesAgent, "Hand off to Sales for cart management and order placement.")
            .Add(triageAgent, supportAgent, "Hand off to Support for issues, returns, defects, delivery problems, and tickets.");
            // .Add(stockAgent, salesAgent, "Hand off to Sales when customer wants to add a product to cart or place an order.")
            // .Add(stockAgent, triageAgent, "Hand off to Triage when product browsing is done or the topic changes.")
            // .Add(salesAgent, stockAgent, "Hand off to Stock when customer wants to browse or search for more products.")
            // .Add(salesAgent, supportAgent, "Hand off to Support when customer has an issue or needs a support ticket.")
            // .Add(salesAgent, triageAgent, "Hand off to Triage when sales task is complete or topic changes.")
            // .Add(supportAgent, stockAgent, "Hand off to Stock when customer wants to browse products.")
            // .Add(supportAgent, salesAgent, "Hand off to Sales when customer wants to manage cart or place an order.")
            // .Add(supportAgent, triageAgent, "Hand off to Triage when support request is resolved or topic changes.");

        var orchestration = new HandoffOrchestration<ChatHistory, string>(handoffs, triageAgent, stockAgent, salesAgent, supportAgent)
        {
            StreamingResponseCallback = streamingCallback,
            LoggerFactory = baseKernel.LoggerFactory
        };

        return (orchestration, chatService);
    }

    private static Kernel BuildBaseKernel(LlmOptions settings, ILoggerFactory loggerFactory)
    {
        var builder = Kernel.CreateBuilder();
        builder.Services.AddSingleton(loggerFactory);
        builder.Services.AddSingleton(typeof(ILogger<>), typeof(Logger<>));
        builder.AddOpenAIChatCompletion(
            modelId: settings.ModelId,
            apiKey: settings.ApiKey);
        return builder.Build();
    }
}
