using System.Text.Json;
using _03_AgenticChat.Domain;
using _03_AgenticChat.Infrastructure.Langfuse;
using _03_AgenticChat.Infrastructure.Persistence;
using _03_AgenticChat.Infrastructure.Persistence.Seeders;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Agents.Orchestration;
using Microsoft.SemanticKernel.Agents.Runtime.InProcess;
using Microsoft.SemanticKernel.ChatCompletion;

namespace _03_AgenticChat;

public class Chat(
    IOptions<LlmOptions> options,
    AgentOrchestrationFactory orchestrationFactory,
    TechShopDbContext dbContext,
    TimeProvider timeProvider)
{
    private readonly LlmOptions _options = options.Value;
    private readonly SemaphoreSlim _dbLock = new(1, 1);

    public async Task RunAsync()
    {
        var userId = UserSeeder.DefaultUserId;

        var user = await dbContext.Users
            .Include(u => u.ShoppingCart)
            .AsTracking()
            .FirstAsync(u => u.Id == userId);

        // Streaming callback — tracks agent handoffs and streams tokens to console
        string? lastAgent = null;
        OrchestrationStreamingCallback streamingCallback = (response, isFinal) =>
        {
            var authorName = response.AuthorName;
            if (authorName != lastAgent)
            {
                if (!string.IsNullOrEmpty(authorName) && !string.IsNullOrEmpty(lastAgent))
                {
                    Console.WriteLine();
                    Console.WriteLine($"  [Handoff: {lastAgent} → {authorName}]");
                }

                lastAgent = authorName;
                Console.Write($"{authorName}: ");
            }

            if (!isFinal && !string.IsNullOrEmpty(response.Content))
            {
                Console.Write(response.Content);
            }

            if (!isFinal)
            {
                return ValueTask.CompletedTask;
            }

            return ValueTask.CompletedTask;
        };

        // Load or create session for persistence
        var session = await LoadOrCreateSessionAsync(user.Id);
        var chatHistory = BuildChatHistory(session);

        // Function invocation filter — logs and persists tool calls/results
        var functionFilter = new PersistingFunctionInvocationFilter(session, dbContext, timeProvider, _dbLock);

        // Create agents & orchestration
        var (orchestration, chatService) = orchestrationFactory.Create(user, streamingCallback, functionFilter);

        var reducer = new ChatHistorySummarizationReducer(chatService, targetCount: 10, thresholdCount: 2);

        // For new sessions, add tool simulation messages for context
        if (session.Messages.Count == 0)
        {
            var now = timeProvider.GetUtcNow();
            AddToolSimulations(chatHistory, user, now);

            // Persist simulation messages to session
            foreach (var msg in chatHistory)
            {
                var timestamped = AgenticChatMessageContent.CreateFrom(msg, now);
                session.AddMessage(timestamped, now);
            }

            await dbContext.SaveChangesAsync();
        }

        Console.WriteLine($"Model: {_options.ModelId}");
        Console.WriteLine($"Welcome, {user.FirstName}! Type 'exit' to quit.");
        Console.WriteLine();

        while (true)
        {
            Console.Write("You> ");
            var input = Console.ReadLine();

            if (string.IsNullOrWhiteSpace(input) || input.Equals("exit", StringComparison.OrdinalIgnoreCase))
            {
                await dbContext.SaveChangesAsync();
                break;
            }

            // Add user message to history
            chatHistory.AddUserMessage(input);

            var now = timeProvider.GetUtcNow();
            session.AddMessage(
                AgenticChatMessageContent.CreateFrom(AuthorRole.User, input, now), now);

            Console.Write("AI> ");

            using (LangfuseTracing.Start("UwGroup:AgenticChat", sessionId: session.Id, userId: user.Id))
            {
                // Fresh runtime per message — runtime becomes idle after each orchestration cycle
                var runtime = new InProcessRuntime();
                await runtime.StartAsync();

                var result = await orchestration.InvokeAsync(chatHistory, runtime);
                var response = await result.GetValueAsync(TimeSpan.FromMinutes(5));

                await runtime.RunUntilIdleAsync();

                // Add assistant response with agent author to history and persist
                chatHistory.AddAssistantMessage(response);

                now = timeProvider.GetUtcNow();
                await _dbLock.WaitAsync();
                try
                {
                    session.AddMessage(
                        AgenticChatMessageContent.CreateFrom(
                            AuthorRole.Assistant, response, now, authorName: lastAgent), now);
                    await dbContext.SaveChangesAsync();
                }
                finally
                {
                    _dbLock.Release();
                }
            }

            // Reduce chat history if it exceeds thresholds
            var wasReduced = await chatHistory.ReduceInPlaceAsync(reducer, CancellationToken.None);
            if (wasReduced)
            {
                var summaryMsg = chatHistory.LastOrDefault(m =>
                    m.Metadata?.ContainsKey(ChatHistorySummarizationReducer.SummaryMetadataKey) == true);
                if (summaryMsg is not null)
                {
                    var summaryNow = timeProvider.GetUtcNow();
                    var timestamped = AgenticChatMessageContent.CreateFrom(summaryMsg, summaryNow, isSummary: true);
                    session.AddMessage(timestamped, summaryNow);
                    await dbContext.SaveChangesAsync();
                }
            }

            Console.WriteLine();
        }
    }

    private static void AddToolSimulations(ChatHistory chatHistory, User user, DateTimeOffset now)
    {
        var userIdArgs = new Dictionary<string, object?> { ["user_id"] = user.Id };

        var simulations = new List<ToolSimulation>
        {
            new("get_current_date", null, now.ToString("yyyy-MM-dd HH:mm:ss 'UTC'")),
            new("get_language", null, "pl"),
            new("get_customer_context", userIdArgs,
                new UserDto(user.FirstName, user.LastName, user.Email)),
        };

        if (user.ShoppingCart.Count > 0)
        {
            simulations.Add(new ToolSimulation("get_cart", userIdArgs,
                user.ShoppingCart.Select(i =>
                        new ShoppingCartItemDto(i.ProductId, i.ProductName, i.Quantity, i.UnitPrice,
                            i.Quantity * i.UnitPrice))
                    .ToList()));
        }

        // Assistant message with function call items
        var functionCalls = new ChatMessageContent(AuthorRole.Assistant, []);
        foreach (var sim in simulations)
        {
            var callId = Guid.NewGuid().ToString("N")[..8];
            sim.CallId = callId;

            KernelArguments? args = null;
            if (sim.Arguments is not null)
            {
                args = [];
                foreach (var (key, value) in sim.Arguments)
                    args[key] = value;
            }

            functionCalls.Items.Add(new FunctionCallContent(
                functionName: sim.FunctionName,
                pluginName: null,
                id: callId,
                arguments: args));
        }

        chatHistory.Add(functionCalls);

        // Tool result messages
        foreach (var sim in simulations)
        {
            var resultJson = sim.Result is string s ? s : JsonSerializer.Serialize(sim.Result);

            var toolMsg = new ChatMessageContent(AuthorRole.Tool, [
                new FunctionResultContent(
                    functionName: sim.FunctionName,
                    pluginName: null,
                    callId: sim.CallId,
                    result: resultJson)
            ]);
            toolMsg.AuthorName = sim.FunctionName;
            toolMsg.Content = resultJson;

            chatHistory.Add(toolMsg);
        }
    }

    private async Task<ChatSession> LoadOrCreateSessionAsync(Guid userId)
    {
        var now = timeProvider.GetUtcNow();
        var session = ChatSession.Create(userId, now);
        dbContext.ChatSessions.Add(session);
        await dbContext.SaveChangesAsync();

        return session;
    }

    private static ChatHistory BuildChatHistory(ChatSession session)
    {
        var chatHistory = new ChatHistory();
        var messages = session.Messages;

        // Find the last summary — skip older messages, keep from summary onwards
        var lastSummaryIndex = messages.FindLastIndex(m => m.IsSummary);

        var conversationMessages = lastSummaryIndex >= 0
            ? messages.Skip(lastSummaryIndex)
            : messages;

        foreach (var msg in conversationMessages)
        {
            chatHistory.Add(msg);
        }

        return chatHistory;
    }

    private record ToolSimulation(string FunctionName, Dictionary<string, object?>? Arguments, object Result)
    {
        public string CallId { get; set; } = string.Empty;
    }

    /// <summary>
    /// Logs function invocations to console and persists tool call/result messages to the session.
    /// Matches the AgenticChatSpaceJob pattern for tool invocation tracking.
    /// </summary>
    private sealed class PersistingFunctionInvocationFilter(
        ChatSession session,
        TechShopDbContext dbContext,
        TimeProvider timeProvider,
        SemaphoreSlim dbLock) : IAutoFunctionInvocationFilter
    {
        public async Task OnAutoFunctionInvocationAsync(
            AutoFunctionInvocationContext context,
            Func<AutoFunctionInvocationContext, Task> next)
        {
            var pluginName = context.Function.PluginName ?? "unknown";
            var functionName = context.Function.Name;
            var toolCallId = context.ToolCallId ?? Guid.NewGuid().ToString("N")[..8];

            Console.WriteLine($"  → Invoking {pluginName}.{functionName}...");

            await next(context);

            var resultObject = context.Result.GetValue<object>();
            var resultJson = resultObject is null
                ? string.Empty
                : JsonSerializer.Serialize(resultObject);

            Console.WriteLine($"  ← {functionName} returned: {resultObject?.GetType().Name ?? "null"}");

            // Persist tool call and result in a single commit
            await dbLock.WaitAsync();
            try
            {
                var now = timeProvider.GetUtcNow();

                KernelArguments? args = null;
                if (context.Arguments is { Count: > 0 })
                {
                    args = [];
                    foreach (var (key, value) in context.Arguments)
                        args[key] = value;
                }

                var callMsg = AgenticChatMessageContent.CreateFrom(
                    AuthorRole.Assistant,
                    new KernelContent[]
                    {
                        new FunctionCallContent(functionName, pluginName, toolCallId, args)
                    },
                    now,
                    authorName: null);
                session.AddMessage(callMsg, now);

                var resultMsg = AgenticChatMessageContent.CreateFrom(
                    AuthorRole.Tool,
                    new KernelContent[]
                    {
                        new FunctionResultContent(functionName, pluginName, toolCallId, resultJson)
                    },
                    now,
                    authorName: pluginName);
                resultMsg.Content = resultJson;
                session.AddMessage(resultMsg, now);

                await dbContext.SaveChangesAsync();
            }
            finally
            {
                dbLock.Release();
            }
        }
    }
}
