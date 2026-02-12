using _02_InteractiveChat.Domain;
using _02_InteractiveChat.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;

namespace _02_InteractiveChat;

public class Chat(
    IOptions<LlmOptions> options,
    Kernel kernel,
    IPromptExecutionSettingsFactory executionSettingsFactory,
    User user,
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

        ---
        ## Current session context
        - Customer: {{$firstName}} {{$lastName}}
        - Email: {{$email}}
        - Shopping cart: {{$shoppingCart}}
        """;

    public async Task RunAsync()
    {
        Console.WriteLine($"Model: {_options.ModelId}");
        Console.WriteLine($"Welcome, {user.FirstName}! Type 'exit' to quit.");
        Console.WriteLine();

        var chatService = kernel.GetRequiredService<IChatCompletionService>();
        var chatHistory = new ChatHistory();

        var session = await LoadOrCreateSessionAsync();

        var systemMessage = SystemPrompt
            .Replace("{{$firstName}}", user.FirstName)
            .Replace("{{$lastName}}", user.LastName)
            .Replace("{{$email}}", user.Email)
            .Replace("{{$shoppingCart}}", user.ShoppingCart.Count == 0
                ? "empty"
                : string.Join(", ", user.ShoppingCart.Select(i => $"{i.Quantity}x {i.ProductName}")));

        chatHistory.AddSystemMessage(systemMessage);

        // Restore previous messages from the session
        foreach (var msg in session.Messages)
        {
            chatHistory.Add(new ChatMessageContent(msg.Role, msg.Content));
        }

        // Summarization reducer — keeps last 10 messages, with 2-message threshold window
        var reducer = new ChatHistorySummarizationReducer(chatService, targetCount: 10, thresholdCount: 2);

        while (true)
        {
            Console.Write("You> ");
            var input = Console.ReadLine();

            if (string.IsNullOrWhiteSpace(input) || input.Equals("exit", StringComparison.OrdinalIgnoreCase))
                break;

            var now = timeProvider.GetUtcNow();

            chatHistory.AddUserMessage(input);

            var userMessage = TimestampedChatMessageContent.Create(AuthorRole.User, input, now);
            session.AddMessage(userMessage, now);

            var executionSettings = executionSettingsFactory.Create();

            Console.Write("AI> ");

            var fullResponse = string.Empty;
            await foreach (var chunk in chatService.GetStreamingChatMessageContentsAsync(chatHistory, executionSettings, kernel))
            {
                Console.Write(chunk.Content);
                fullResponse += chunk.Content;
            }

            chatHistory.AddAssistantMessage(fullResponse);

            var assistantNow = timeProvider.GetUtcNow();
            var assistantMessage = TimestampedChatMessageContent.Create(AuthorRole.Assistant, fullResponse, assistantNow);
            session.AddMessage(assistantMessage, assistantNow);

            await dbContext.SaveChangesAsync();

            // Summarize if history grows too large
            await chatHistory.ReduceInPlaceAsync(reducer, CancellationToken.None);

            Console.WriteLine();
            Console.WriteLine();
        }
    }

    private async Task<ChatSession> LoadOrCreateSessionAsync()
    {
        var session = await dbContext.ChatSessions
            .Where(s => s.UserId == user.Id)
            .OrderByDescending(s => s.LastMessagedAt)
            .FirstOrDefaultAsync();

        if (session is not null)
            return session;

        var now = timeProvider.GetUtcNow();
        session = ChatSession.Create(user.Id, now);
        dbContext.ChatSessions.Add(session);
        await dbContext.SaveChangesAsync();

        return session;
    }
}

// --- Original Chat.cs (before persistence) ---
// public class Chat(IOptions<LlmOptions> options, Kernel kernel, IPromptExecutionSettingsFactory executionSettingsFactory, UserContext userContext)
// {
//     private readonly LlmOptions _options = options.Value;
//
//     public async Task RunAsync()
//     {
//         Console.WriteLine($"Model: {_options.ModelId}");
//         Console.WriteLine($"Welcome, {userContext.FirstName}! Type 'exit' to quit.");
//         Console.WriteLine();
//
//         var chatService = kernel.GetRequiredService<IChatCompletionService>();
//         var chatHistory = new ChatHistory();
//
//         var systemMessage = SystemPrompt
//             .Replace("{{$firstName}}", userContext.FirstName)
//             .Replace("{{$lastName}}", userContext.LastName)
//             .Replace("{{$email}}", userContext.Email)
//             .Replace("{{$shoppingCart}}", userContext.ShoppingCart.Count == 0
//                 ? "empty"
//                 : string.Join(", ", userContext.ShoppingCart.Select(i => $"{i.Quantity}x {i.ProductName}")));
//
//         chatHistory.AddSystemMessage(systemMessage);
//
//         while (true)
//         {
//             Console.Write("You> ");
//             var input = Console.ReadLine();
//
//             if (string.IsNullOrWhiteSpace(input) || input.Equals("exit", StringComparison.OrdinalIgnoreCase))
//                 break;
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
//             chatHistory.AddAssistantMessage(fullResponse);
//
//             Console.WriteLine();
//             Console.WriteLine();
//         }
//     }
// }
