using Microsoft.Extensions.Options;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;

namespace _02_InteractiveChat;

public class Chat(IOptions<LlmOptions> options, Kernel kernel, IPromptExecutionSettingsFactory executionSettingsFactory, UserContext userContext)
{
    private readonly LlmOptions _options = options.Value;

    private const string SystemPrompt =
        """
        You are a helpful e-commerce assistant for TechHaven — an online store specializing in PC hardware, laptops and computer components.

        Current customer information:
        - Name: {{$firstName}} {{$lastName}}
        - Email: {{$email}}
        - Shopping cart items: {{$shoppingCart}}

        Your responsibilities:
        - Help customers search for products (GPUs, CPUs, RAM, SSDs, motherboards, laptops, PSUs, cases)
        - Provide product recommendations based on customer needs
        - Manage the shopping cart (add, remove, view items)
        - Confirm orders when the customer is ready
        - Create support tickets for issues (returns, defects, delivery problems)
        - Always be polite, concise and use the customer's first name

        Always use the available functions to look up products and manage orders — never invent product data.
        """;

    public async Task RunAsync()
    {
        Console.WriteLine($"Model: {_options.ModelId}");
        Console.WriteLine($"Welcome, {userContext.FirstName}! Type 'exit' to quit.");
        Console.WriteLine();

        kernel.ImportPluginFromObject(new TechShopPlugin(userContext), "TechShop");

        var chatService = kernel.GetRequiredService<IChatCompletionService>();
        var chatHistory = new ChatHistory();

        var systemMessage = SystemPrompt
            .Replace("{{$firstName}}", userContext.FirstName)
            .Replace("{{$lastName}}", userContext.LastName)
            .Replace("{{$email}}", userContext.Email)
            .Replace("{{$shoppingCart}}", userContext.ShoppingCart.Count == 0
                ? "empty"
                : string.Join(", ", userContext.ShoppingCart.Select(i => $"{i.Quantity}x {i.ProductName}")));

        chatHistory.AddSystemMessage(systemMessage);

        while (true)
        {
            Console.Write("You> ");
            var input = Console.ReadLine();

            if (string.IsNullOrWhiteSpace(input) || input.Equals("exit", StringComparison.OrdinalIgnoreCase))
                break;

            chatHistory.AddUserMessage(input);

            var executionSettings = executionSettingsFactory.Create();

            Console.Write("AI> ");

            var fullResponse = string.Empty;
            await foreach (var chunk in chatService.GetStreamingChatMessageContentsAsync(chatHistory, executionSettings, kernel))
            {
                Console.Write(chunk.Content);
                fullResponse += chunk.Content;
            }

            chatHistory.AddAssistantMessage(fullResponse);

            Console.WriteLine();
            Console.WriteLine();
        }
    }
}