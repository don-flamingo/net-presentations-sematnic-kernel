using System.ComponentModel;
using _02_InteractiveChat.Domain;
using _02_InteractiveChat.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.SemanticKernel;

namespace _02_InteractiveChat;

public class TechShopPlugin(TechShopDbContext dbContext, TimeProvider timeProvider)
{
    private static User GetUser(Kernel kernel) =>
        kernel.Data.TryGetValue(KernelDataKeys.User, out var value) && value is User user
            ? user
            : throw new InvalidOperationException("User not found in Kernel.Data. Set it before invoking plugin functions.");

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

        var user = GetUser(kernel);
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
        var user = GetUser(kernel);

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
        var user = GetUser(kernel);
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
        var user = GetUser(kernel);

        if (user.ShoppingCart.Count == 0)
            return "Cannot confirm order — shopping cart is empty.";

        var total = user.ShoppingCart.Sum(i => i.Quantity * i.UnitPrice);
        var itemCount = user.ShoppingCart.Sum(i => i.Quantity);
        var orderId = $"ORD-{DateTime.UtcNow:yyyyMMddHHmmss}";

        user.ClearCart();

        return $"Order {orderId} confirmed! {itemCount} item(s), total: ${total:F2}. " +
               $"Confirmation sent to {user.Email}.";
    }

    [KernelFunction("create_support_ticket")]
    [Description("Create a support ticket for issues like returns, defects, delivery problems, or general inquiries.")]
    public string CreateSupportTicket(
        Kernel kernel,
        [Description("Subject of the support ticket")] string subject,
        [Description("Detailed description of the issue")] string description)
    {
        var user = GetUser(kernel);
        var ticket = SupportTicket.Create(user.Id, subject, description, timeProvider.GetUtcNow());

        dbContext.SupportTickets.Add(ticket);

        return $"Support ticket {ticket.Id} created for {user.FirstName} {user.LastName}. " +
               $"Subject: '{subject}'. We will respond to {user.Email} within 24 hours.";
    }

    [KernelFunction("get_support_tickets")]
    [Description("List all support tickets for the current user.")]
    public async Task<object> GetSupportTicketsAsync(Kernel kernel)
    {
        var user = GetUser(kernel);
        var tickets = await dbContext.SupportTickets
            .Where(t => t.UserId == user.Id)
            .ToListAsync();

        if (tickets.Count == 0)
            return $"No support tickets found for {user.Email}.";

        return tickets.Select(t => new
        {
            t.Id,
            t.Subject,
            t.Description,
            t.CreatedAt
        });
    }
}
