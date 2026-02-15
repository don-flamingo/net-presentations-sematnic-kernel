using System.ComponentModel;
using _03_AgenticChat.Domain;
using _03_AgenticChat.Infrastructure.Persistence;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Agents;
using Microsoft.SemanticKernel.Connectors.OpenAI;

namespace _03_AgenticChat.Agents;

public static class SalesAgent
{
    public const string AgentName = "Sales";

    public static ChatCompletionAgent Create(Kernel baseKernel, IServiceProvider sp)
    {
        var kernel = baseKernel.Clone();
        kernel.Plugins.AddFromType<SalesPlugin>("Sales", sp);

        const string instructions =
            """
            You are a sales specialist for TechHaven — an online store specializing in PC hardware, laptops and computer components.

            ## Responsibilities
            - Manage the shopping cart (add, remove, view items)
            - Confirm orders when the customer is ready

            ## Guidelines
            - Always use the available functions to manage the cart and orders
            - If the cart has items, briefly acknowledge them when relevant
            - Always be polite, concise and use the customer's first name

            If the customer wants to browse or search for products, hand off to Stock.
            If the customer has issues (returns, defects, tickets), hand off to Support.
            """;

        return new ChatCompletionAgent
        {
            Name = AgentName,
            // MUST HAVE: https://github.com/microsoft/semantic-kernel/issues/12987
            Description = "Sales specialist for cart management and order placement.",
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

public class SalesPlugin(TechShopDbContext dbContext)
{
    [KernelFunction("add_to_cart")]
    [Description("Add a product to the user's shopping cart.")]
    public async Task<string> AddToCartAsync(
        Kernel kernel,
        [Description("The product ID (GUID) to add")] Guid productId,
        [Description("Quantity to add")] int quantity = 1)
    {
        var product = await dbContext.Products.FindAsync(productId);
        if (product is null)
            return "Product not found.";

        if (!product.HasSufficientStock(quantity))
            return $"Insufficient stock. Only {product.Stock} units available.";

        var user = kernel.GetUser();
        var item = ShoppingCartItem.Create(user.Id, product.Id, product.Name, quantity, product.Price);
        user.AddToCart(item);

        if (user.ShoppingCart.Contains(item))
            dbContext.Add(item);

        return $"Added {quantity}x {product.Name} to cart.";
    }

    [KernelFunction("get_cart")]
    [Description("View the current contents of the user's shopping cart with totals.")]
    public object GetCart(Kernel kernel)
    {
        var user = kernel.GetUser();

        if (user.ShoppingCart.Count == 0)
            return "Shopping cart is empty.";

        return new
        {
            Items = user.ShoppingCart.Select(i => new
            {
                i.ProductName,
                i.Quantity,
                i.UnitPrice,
                Subtotal = i.Quantity * i.UnitPrice
            }),
            Total = user.ShoppingCart.Sum(i => i.Quantity * i.UnitPrice)
        };
    }

    [KernelFunction("remove_from_cart")]
    [Description("Remove a product from the user's shopping cart.")]
    public string RemoveFromCart(
        Kernel kernel,
        [Description("The product ID (GUID) to remove")] Guid productId)
    {
        var user = kernel.GetUser();
        var item = user.ShoppingCart.FirstOrDefault(i => i.ProductId == productId);
        if (item is null)
            return "Product not found in cart.";

        var shopItem = user.RemoveFromCart(productId);
        if (shopItem is null) return "Product not found in cart.";

        dbContext.Remove(shopItem);

        return $"Removed {item.ProductName} from cart.";
    }

    [KernelFunction("confirm_order")]
    [Description("Confirm and place the order for all items currently in the shopping cart.")]
    public string ConfirmOrder(Kernel kernel)
    {
        var user = kernel.GetUser();

        if (user.ShoppingCart.Count == 0)
            return "Cannot confirm order — shopping cart is empty.";

        var total = user.ShoppingCart.Sum(i => i.Quantity * i.UnitPrice);
        var itemCount = user.ShoppingCart.Sum(i => i.Quantity);
        var orderId = $"ORD-{DateTime.UtcNow:yyyyMMddHHmmss}";

        user.ClearCart();

        return $"Order {orderId} confirmed! {itemCount} item(s), total: ${total:F2}. " +
               $"Confirmation sent to {user.Email}.";
    }
}
