using _02_InteractiveChat.Domain;
using _02_InteractiveChat.Infrastructure.Persistence;
using _02_InteractiveChat.Infrastructure.Persistence.Seeders;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Text.Json;
using _02_InteractiveChat.Infrastructure.Langfuse;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;

namespace _02_InteractiveChat;

#region Interactive Chat
// public class Chat(
//     Kernel kernel,
//     IPromptExecutionSettingsFactory executionSettingsFactory,
//     TechShopDbContext dbContext)
// {
//     private const string SystemPrompt =
//         """
//         You are a helpful e-commerce assistant for TechHaven — an online store specializing in PC hardware, laptops and computer components.
//
//         ## Responsibilities
//         - Help customers search for products (GPUs, CPUs, RAM, SSDs, motherboards, laptops, PSUs, cases)
//         - Provide product recommendations based on customer needs and budget
//         - Manage the shopping cart (add, remove, view items)
//         - Confirm orders when the customer is ready
//         - Create support tickets for issues (returns, defects, delivery problems)
//
//         ## Guidelines
//         - Always use the available functions to look up products and manage orders — never invent product data
//         - When recommending products, consider the customer's budget and use case
//         - Proactively suggest complementary products (e.g., a PSU when buying a GPU)
//         - If the cart has items, briefly acknowledge them when relevant
//         - For support tickets, always gather enough detail before creating one
//         - Always be polite, concise and use the customer's first name
//
//         ---
//         ## Current session context
//         - Customer: {{$firstName}} {{$lastName}}
//         - Email: {{$email}}
//         - Shopping cart: {{$shoppingCart}}
//         """;
//
//     public async Task RunAsync()
//     {
//         var userId = UserSeeder.DefaultUserId;
//         var chatService = kernel.GetRequiredService<IChatCompletionService>();
//         var chatHistory = new ChatHistory();
//         var user = await dbContext.Users
//             .Include(u => u.ShoppingCart)
//             .AsTracking()
//             .FirstAsync(u => u.Id == userId);
//
//         kernel.Data[KernelDataKeys.User] = user;
//
//         var systemMessage = BuildSystemMessage(user);
//         chatHistory.AddSystemMessage(systemMessage);
//
//         while (true)
//         {
//             Console.Write("You> ");
//             
//             var input = Console.ReadLine();
//             if (string.IsNullOrWhiteSpace(input) || input.Equals("exit", StringComparison.OrdinalIgnoreCase)) break;
//             chatHistory.AddUserMessage(input);
//             var executionSettings = executionSettingsFactory.Create();
//             Console.Write("AI> ");
//             var fullResponse = string.Empty;
//             await foreach (var chunk in chatService.GetStreamingChatMessageContentsAsync(chatHistory, executionSettings,
//                                kernel))
//             {
//                 Console.Write(chunk.Content);
//                 fullResponse += chunk.Content;
//             }
//
//             chatHistory.AddAssistantMessage(fullResponse);
//             Console.WriteLine();
//             Console.WriteLine();
//         }
//     }
//
//     private static string BuildSystemMessage(User user) => SystemPrompt
//         .Replace("{{$firstName}}", user.FirstName)
//         .Replace("{{$lastName}}", user.LastName)
//         .Replace("{{$email}}", user.Email)
//         .Replace("{{$shoppingCart}}", user.ShoppingCart.Count == 0
//             ? "empty"
//             : string.Join(", ", user.ShoppingCart.Select(i => $"{i.Quantity}x {i.ProductName}")));
// }
#endregion
#region Interactive Chat / Persistence
// public class Chat(
//     IOptions<LlmOptions> options,
//     Kernel kernel,
//     IPromptExecutionSettingsFactory executionSettingsFactory,
//     TechShopDbContext dbContext,
//     TimeProvider timeProvider)
// {
//     private readonly LlmOptions _options = options.Value;
//
//     private const string SystemPrompt =
//         """
//         You are a helpful e-commerce assistant for TechHaven — an online store specializing in PC hardware, laptops and computer components.
//
//         ## Responsibilities
//         - Help customers search for products (GPUs, CPUs, RAM, SSDs, motherboards, laptops, PSUs, cases)
//         - Provide product recommendations based on customer needs and budget
//         - Manage the shopping cart (add, remove, view items)
//         - Confirm orders when the customer is ready
//         - Create support tickets for issues (returns, defects, delivery problems)
//
//         ## Guidelines
//         - Always use the available functions to look up products and manage orders — never invent product data
//         - When recommending products, consider the customer's budget and use case
//         - Proactively suggest complementary products (e.g., a PSU when buying a GPU)
//         - If the cart has items, briefly acknowledge them when relevant
//         - For support tickets, always gather enough detail before creating one
//         - Always be polite, concise and use the customer's first name
//
//         ---
//         ## Current session context
//         - Customer: {{$firstName}} {{$lastName}}
//         - Email: {{$email}}
//         - Shopping cart: {{$shoppingCart}}
//         """;
//
//     public async Task RunAsync()
//     {
//         var userId = UserSeeder.DefaultUserId;
//         Guid? sessionId = new Guid("c9ca9e60-e9a7-4fac-950b-8b18a0b02480");
//
//         var user = await dbContext.Users
//             .Include(u => u.ShoppingCart)
//             .AsTracking()
//             .FirstAsync(u => u.Id == userId);
//         
//         kernel.Data[KernelDataKeys.User] = user;
//
//         Console.WriteLine($"Model: {_options.ModelId}");
//         Console.WriteLine($"Welcome, {user.FirstName}! Type 'exit' to quit.");
//         Console.WriteLine();
//
//         var chatService = kernel.GetRequiredService<IChatCompletionService>();
//
//         var session = await LoadOrCreateSessionAsync(user.Id, sessionId);
//         var isNewSession = session.Messages.Count == 0;
//         if (isNewSession)
//         {
//             var systemMessage = BuildSystemMessage(user);
//             var now = timeProvider.GetUtcNow();
//             var systemTimestamped = InteractiveChatMessageContent.CreateFrom(
//                 AuthorRole.System, systemMessage, now);
//             session.AddMessage(systemTimestamped, now);
//             await dbContext.SaveChangesAsync();
//         }
//
//         var chatHistory = BuildChatHistory(session);
//         var reducer = new ChatHistorySummarizationReducer(chatService, targetCount: 10, thresholdCount: 2);
//
//         while (true)
//         {
//             Console.Write("You> ");
//             var input = Console.ReadLine();
//
//             if (string.IsNullOrWhiteSpace(input) || input.Equals("exit", StringComparison.OrdinalIgnoreCase))
//             {
//                 await dbContext.SaveChangesAsync();
//                 break;
//             }
//             
//             var countBeforeExchange = chatHistory.Count;
//
//             chatHistory.AddUserMessage(input);
//
//             var executionSettings = executionSettingsFactory.Create();
//
//             Console.Write("AI> ");
//
//             var fullResponse = string.Empty;
//             await foreach (var chunk in chatService.GetStreamingChatMessageContentsAsync(chatHistory, executionSettings, kernel))
//             {
//                 Console.Write(chunk.Content);
//                 fullResponse += chunk.Content;
//             }
//             
//             Console.WriteLine();
//
//             chatHistory.AddAssistantMessage(fullResponse);
//
//             var now = timeProvider.GetUtcNow();
//             for (var i = countBeforeExchange; i < chatHistory.Count; i++)
//             {
//                 var msg = chatHistory[i];
//                 var timestamped = InteractiveChatMessageContent.CreateFrom(msg, now);
//                 session.AddMessage(timestamped, now);
//             }
//             
//             var wasReduced = await chatHistory.ReduceInPlaceAsync(reducer, CancellationToken.None);
//             if (wasReduced)
//             {
//                 var summaryMsg = chatHistory.LastOrDefault(m => m.Metadata?.ContainsKey(ChatHistorySummarizationReducer.SummaryMetadataKey) == true);
//                 if (summaryMsg is not null)
//                 {
//                     AddSummaryMsg(summaryMsg, session);
//                 }
//             }
//             
//             await dbContext.SaveChangesAsync();
//
//             Console.WriteLine();
//         }
//     }
//
//     private static string BuildSystemMessage(User user) => SystemPrompt
//             .Replace("{{$firstName}}", user.FirstName)
//             .Replace("{{$lastName}}", user.LastName)
//             .Replace("{{$email}}", user.Email)
//             .Replace("{{$shoppingCart}}", user.ShoppingCart.Count == 0
//                 ? "empty"
//                 : string.Join(", ", user.ShoppingCart.Select(i => $"{i.Quantity}x {i.ProductName}")));
//
//     private async Task<ChatSession> LoadOrCreateSessionAsync(Guid userId, Guid? sessionId)
//     {
//         if (sessionId.HasValue)
//         {
//             var existing = await dbContext.ChatSessions.FindAsync(sessionId.Value);
//             if (existing is not null)
//                 return existing;
//         }
//
//         var now = timeProvider.GetUtcNow();
//         var session = ChatSession.Create(userId, now);
//         dbContext.ChatSessions.Add(session);
//         await dbContext.SaveChangesAsync();
//
//         return session;
//     }
//
//     private static ChatHistory BuildChatHistory(ChatSession session)
//     {
//         var chatHistory = new ChatHistory();
//         var messages = session.Messages;
//
//         var systemMsg = messages.FirstOrDefault(m => m.Role == AuthorRole.System);
//         if (systemMsg is not null)
//         {
//             chatHistory.AddSystemMessage(systemMsg.Content ?? string.Empty);
//         }
//
//         var lastSummaryIndex = messages.FindLastIndex(m => m.IsSummary);
//
//         var conversationMessages = lastSummaryIndex >= 0
//             ? messages.Skip(lastSummaryIndex)
//             : messages.Where(m => m.Role != AuthorRole.System);
//
//         foreach (var msg in conversationMessages)
//         {
//             chatHistory.Add(msg);
//         }
//
//         return chatHistory;
//     }
//     
//     private void AddSummaryMsg(ChatMessageContent summaryMsg, ChatSession session)
//     {
//         var summaryNow = timeProvider.GetUtcNow();
//         var timestamped = InteractiveChatMessageContent.CreateFrom(
//             summaryMsg, summaryNow, isSummary: true);
//         session.AddMessage(timestamped, summaryNow);
//     }
// }
#endregion

#region Interactive Chat / Tool simulation / Filters / Engineering Platform
public class Chat(
    IOptions<LlmOptions> options,
    Kernel kernel,
    IPromptExecutionSettingsFactory executionSettingsFactory,
    TechShopDbContext dbContext,
    TimeProvider timeProvider)
{
    private readonly LlmOptions _options = options.Value;

    private const string SystemPrompt =
        """
        You are a helpful e-commerce assistant for TechHaven — an online store specializing in PC hardware, laptops and computer components.

        ## Responsibilities
        - Help customers search for products (GPUs, CPUs, RAM, SSDs, motherboards, laptops, PSUs, cases)
        - Provide product recommendations based on customer needs and budget
        - Manage the shopping cart (add, remove, view items)
        - Confirm orders when the customer is ready
        - Create support tickets for issues (returns, defects, delivery problems)

        ## Guidelines
        - Always use the available functions to look up products and manage orders — never invent product data
        - When recommending products, consider the customer's budget and use case
        - Proactively suggest complementary products (e.g., a PSU when buying a GPU)
        - If the cart has items, briefly acknowledge them when relevant
        - For support tickets, always gather enough detail before creating one
        - Always be polite, concise and use the customer's first name
        """;

    public async Task RunAsync()
    {
        var userId = UserSeeder.DefaultUserId;
        Guid? sessionId = null;

        var user = await dbContext.Users
            .Include(u => u.ShoppingCart)
            .AsTracking()
            .FirstAsync(u => u.Id == userId);
        
        kernel.Data[KernelDataKeys.User] = user;
        
        // ADD KERNAL FUNCTION INVOCATION FILTER
        kernel.AutoFunctionInvocationFilters.Add(new InteractiveChatFilter());

        Console.WriteLine($"Model: {_options.ModelId}");
        Console.WriteLine($"Welcome, {user.FirstName}! Type 'exit' to quit.");
        Console.WriteLine();

        var chatService = kernel.GetRequiredService<IChatCompletionService>();

        var session = await LoadOrCreateSessionAsync(user.Id, sessionId);
        var isNewSession = session.Messages.Count == 0;
        if (isNewSession)
        {
            var now = timeProvider.GetUtcNow();
            var systemTimestamped = InteractiveChatMessageContent.CreateFrom(
                AuthorRole.System, SystemPrompt, now);
            session.AddMessage(systemTimestamped, now);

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
                        new ShoppingCartItemDto(i.ProductId, i.ProductName, i.Quantity, i.UnitPrice, i.Quantity * i.UnitPrice))
                        .ToList()));
            }

            var (assistantMsg, toolMsgs) = CreateToolSimulationMessages(now, [.. simulations]);

            session.AddMessage(assistantMsg, now);
            foreach (var toolMsg in toolMsgs)
                session.AddMessage(toolMsg, now);

            await dbContext.SaveChangesAsync();
        }

        var chatHistory = BuildChatHistory(session);
        var reducer = new ChatHistorySummarizationReducer(chatService, targetCount: 10, thresholdCount: 2);

        while (true)
        {
            Console.Write("You> ");
            var input = Console.ReadLine();

            if (string.IsNullOrWhiteSpace(input) || input.Equals("exit", StringComparison.OrdinalIgnoreCase))
            {
                await dbContext.SaveChangesAsync();
                break;
            }
            
            var countBeforeExchange = chatHistory.Count;

            chatHistory.AddUserMessage(input);

            var executionSettings = executionSettingsFactory.Create();

            Console.Write("AI> ");

            var fullResponse = string.Empty;

            using (var rootActivity = LangfuseTracing.Start("UwGroup:Chat", sessionId: session.Id, userId: user.Id))
            {
                await foreach (var chunk in chatService.GetStreamingChatMessageContentsAsync(chatHistory,
                                   executionSettings, kernel))
                {
                    Console.Write(chunk.Content);
                    fullResponse += chunk.Content;
                }

                chatHistory.AddAssistantMessage(fullResponse);
            }

            var now = timeProvider.GetUtcNow();
            for (var i = countBeforeExchange; i < chatHistory.Count; i++)
            {
                var msg = chatHistory[i];
                var timestamped = InteractiveChatMessageContent.CreateFrom(msg, now);
                session.AddMessage(timestamped, now);
            }
            
            var wasReduced = await chatHistory.ReduceInPlaceAsync(reducer, CancellationToken.None);
            if (wasReduced)
            {
                var summaryMsg = chatHistory.LastOrDefault(m => m.Metadata?.ContainsKey(ChatHistorySummarizationReducer.SummaryMetadataKey) == true);
                if (summaryMsg is not null)
                {
                    AddSummaryMsg(summaryMsg, session);
                }
            }
            
            await dbContext.SaveChangesAsync();

            Console.WriteLine();
        }
    }

    private record ToolSimulation(string FunctionName, Dictionary<string, object?>? Arguments, object Result);

    private static (InteractiveChatMessageContent AssistantMsg, List<InteractiveChatMessageContent> ToolMsgs)
        CreateToolSimulationMessages(DateTimeOffset now, params ToolSimulation[] simulations)
    {
        var functionCalls = new List<KernelContent>();
        var toolMsgs = new List<InteractiveChatMessageContent>();

        foreach (var sim in simulations)
        {
            var callId = Guid.NewGuid().ToString("N")[..8];

            KernelArguments? args = null;
            if (sim.Arguments is not null)
            {
                args = [];
                foreach (var (key, value) in sim.Arguments)
                    args[key] = value;
            }

            functionCalls.Add(new FunctionCallContent(
                functionName: sim.FunctionName,
                pluginName: null,
                id: callId,
                arguments: args));

            var resultJson = sim.Result is string s ? s : JsonSerializer.Serialize(sim.Result);

            var toolMsg = InteractiveChatMessageContent.CreateFrom(
                AuthorRole.Tool,
                [(KernelContent)new FunctionResultContent(
                    functionName: sim.FunctionName,
                    pluginName: null,
                    callId: callId,
                    result: resultJson)],
                now);
            toolMsg.AuthorName = sim.FunctionName;
            toolMsg.Content = resultJson;
            toolMsgs.Add(toolMsg);
        }

        var assistantMsg = InteractiveChatMessageContent.CreateFrom(
            AuthorRole.Assistant, functionCalls, now);

        return (assistantMsg, toolMsgs);
    }

    private async Task<ChatSession> LoadOrCreateSessionAsync(Guid userId, Guid? sessionId)
    {
        if (sessionId.HasValue)
        {
            var existing = await dbContext.ChatSessions.FindAsync(sessionId.Value);
            if (existing is not null)
                return existing;
        }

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

        var systemMsg = messages.FirstOrDefault(m => m.Role == AuthorRole.System);
        if (systemMsg is not null)
        {
            chatHistory.AddSystemMessage(systemMsg.Content ?? string.Empty);
        }

        var lastSummaryIndex = messages.FindLastIndex(m => m.IsSummary);

        var conversationMessages = lastSummaryIndex >= 0
            ? messages.Skip(lastSummaryIndex)
            : messages.Where(m => m.Role != AuthorRole.System);

        foreach (var msg in conversationMessages)
        {
            chatHistory.Add(msg);
        }

        return chatHistory;
    }
    
    private void AddSummaryMsg(ChatMessageContent summaryMsg, ChatSession session)
    {
        var summaryNow = timeProvider.GetUtcNow();
        var timestamped = InteractiveChatMessageContent.CreateFrom(
            summaryMsg, summaryNow, isSummary: true);
        session.AddMessage(timestamped, summaryNow);
    }
    
    private sealed class InteractiveChatFilter: IAutoFunctionInvocationFilter
    {
        public async Task OnAutoFunctionInvocationAsync(
            AutoFunctionInvocationContext context,
            Func<AutoFunctionInvocationContext, Task> next)
        {
            Console.WriteLine($"Invoking {context.Function.Name}...");

            await next(context);
            
            Console.WriteLine();
            Console.WriteLine($"Function returned: {context.Result.GetValue<object>()?.GetType()}");
            Console.WriteLine();
        }
    }
}
#endregion