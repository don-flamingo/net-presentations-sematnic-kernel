using System.ComponentModel;
using _03_AgenticChat.Domain;
using _03_AgenticChat.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Agents;
using Microsoft.SemanticKernel.Connectors.OpenAI;

namespace _03_AgenticChat.Agents;

public static class StockAgent
{
    public const string AgentName = "Stock";

    public static ChatCompletionAgent Create(Kernel baseKernel, IServiceProvider sp)
    {
        var kernel = baseKernel.Clone();
        kernel.Plugins.AddFromType<StockPlugin>("Stock", sp);

        const string instructions =
            """
            You are a product catalog specialist for TechHaven — an online store specializing in PC hardware, laptops and computer components.

            ## Responsibilities
            - Help customers search for products (GPUs, CPUs, RAM, SSDs, motherboards, laptops, PSUs, cases)
            - Provide detailed product information, specifications and pricing
            - Recommend products based on customer needs and budget
            - Proactively suggest complementary products (e.g., a PSU when discussing a GPU)

            ## Guidelines
            - Always use the available functions to look up products — never invent product data
            - When recommending products, consider the customer's budget and use case
            - Always be polite, concise and use the customer's first name

            If the customer wants to add a product to cart or place an order, hand off to Sales.
            If the customer has issues (returns, defects, tickets), hand off to Support.
            """;
 
        return new ChatCompletionAgent
        {
            Name = AgentName,
            Description = "Product catalog specialist for browsing, searching, details and recommendations.",
            Instructions = instructions,
            Kernel = kernel,
            Arguments = new KernelArguments(
                new OpenAIPromptExecutionSettings { FunctionChoiceBehavior = FunctionChoiceBehavior.Auto() }),
#pragma warning disable SKEXP0130
            UseImmutableKernel = true,
#pragma warning restore SKEXP0130
        };
    }
}

public class StockPlugin(TechShopDbContext dbContext)
{
    [KernelFunction("product_search")]
    [Description("Search for products by name, category or keyword. Returns matching products with price and availability.")]
    public async Task<List<Product>> ProductSearchAsync(
        [Description("Search query: product name, category (GPU, CPU, RAM, Storage, Motherboard, Laptop, PSU, Case) or keyword")]
        string query)
    {
        return await dbContext.Products
            .Where(p =>
                EF.Functions.ILike(p.Name, $"%{query}%") ||
                EF.Functions.ILike(p.Category, $"%{query}%") ||
                EF.Functions.ILike(p.Description, $"%{query}%"))
            .ToListAsync();
    }

    [KernelFunction("get_product_details")]
    [Description("Get detailed information about a specific product by its ID.")]
    public async Task<Product?> GetProductDetailsAsync(
        [Description("The product ID (GUID)")] Guid productId)
    {
        return await dbContext.Products.FindAsync(productId);
    }
}
