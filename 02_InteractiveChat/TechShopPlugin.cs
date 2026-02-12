using System.ComponentModel;
using _02_InteractiveChat.Domain;
using _02_InteractiveChat.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.SemanticKernel;

namespace _02_InteractiveChat;

public class TechShopPlugin(TechShopDbContext dbContext, User user)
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

    [KernelFunction("add_to_cart")]
    [Description("Add a product to the user's shopping cart.")]
    public async Task<string> AddToCartAsync(
        [Description("The product ID (GUID) to add")] Guid productId,
        [Description("Quantity to add")] int quantity = 1)
    {
        var product = await dbContext.Products.FindAsync(productId);
        if (product is null)
            return "Product not found.";

        if (!product.HasSufficientStock(quantity))
            return $"Insufficient stock. Only {product.Stock} units available.";

        var item = ShoppingCartItem.Create(product.Id, product.Name, quantity, product.Price);
        user.AddToCart(item);
        await dbContext.SaveChangesAsync();

        return $"Added {quantity}x {product.Name} to cart.";
    }

    [KernelFunction("get_cart")]
    [Description("View the current contents of the user's shopping cart with totals.")]
    public object GetCart()
    {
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
    public async Task<string> RemoveFromCartAsync(
        [Description("The product ID (GUID) to remove")] Guid productId)
    {
        var item = user.ShoppingCart.FirstOrDefault(i => i.ProductId == productId);
        if (item is null)
            return "Product not found in cart.";

        user.RemoveFromCart(productId);
        await dbContext.SaveChangesAsync();

        return $"Removed {item.ProductName} from cart.";
    }

    [KernelFunction("confirm_order")]
    [Description("Confirm and place the order for all items currently in the shopping cart.")]
    public async Task<string> ConfirmOrderAsync()
    {
        if (user.ShoppingCart.Count == 0)
            return "Cannot confirm order — shopping cart is empty.";

        var total = user.ShoppingCart.Sum(i => i.Quantity * i.UnitPrice);
        var itemCount = user.ShoppingCart.Sum(i => i.Quantity);
        var orderId = $"ORD-{DateTime.UtcNow:yyyyMMddHHmmss}";

        user.ClearCart();
        await dbContext.SaveChangesAsync();

        return $"Order {orderId} confirmed! {itemCount} item(s), total: ${total:F2}. " +
               $"Confirmation sent to {user.Email}.";
    }

    [KernelFunction("create_support_ticket")]
    [Description("Create a support ticket for issues like returns, defects, delivery problems, or general inquiries.")]
    public string CreateSupportTicket(
        [Description("Subject of the support ticket")] string subject,
        [Description("Detailed description of the issue")] string description)
    {
        var ticketId = $"TKT-{DateTime.UtcNow:yyyyMMddHHmmss}";

        return $"Support ticket {ticketId} created for {user.FirstName} {user.LastName}. " +
               $"Subject: '{subject}'. We will respond to {user.Email} within 24 hours.";
    }

    [KernelFunction("get_support_tickets")]
    [Description("List all support tickets for the current user.")]
    public string GetSupportTickets()
    {
        return $"No open support tickets found for {user.Email}.";
    }
}

// --- Original TechShopPlugin.cs (before persistence) ---
// public class TechShopPlugin
// {
//     private readonly List<Product> _products;
//     private readonly UserContext _userContext;
//
//     public TechShopPlugin(UserContext userContext)
//     {
//         _userContext = userContext;
//
//         var json = File.ReadAllText("products.json");
//         _products = JsonSerializer.Deserialize<List<Product>>(json, new JsonSerializerOptions
//         {
//             PropertyNameCaseInsensitive = true
//         }) ?? [];
//     }
//
//     [KernelFunction("product_search")]
//     public List<Product> ProductSearch(string query)
//     {
//         return _products
//             .Where(p =>
//                 p.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
//                 p.Category.Contains(query, StringComparison.OrdinalIgnoreCase) ||
//                 p.Description.Contains(query, StringComparison.OrdinalIgnoreCase))
//             .ToList();
//     }
//
//     [KernelFunction("get_product_details")]
//     public Product? GetProductDetails(int productId)
//     {
//         return _products.FirstOrDefault(p => p.Id == productId);
//     }
//
//     [KernelFunction("add_to_cart")]
//     public string AddToCart(int productId, int quantity = 1)
//     {
//         var product = _products.FirstOrDefault(p => p.Id == productId);
//         if (product is null) return "Product not found.";
//         if (product.Stock < quantity) return $"Insufficient stock. Only {product.Stock} units available.";
//         var existing = _userContext.ShoppingCart.FirstOrDefault(i => i.ProductId == productId);
//         if (existing is not null) { existing.Quantity += quantity; }
//         else { _userContext.ShoppingCart.Add(new ShoppingCartItem { ProductId = product.Id, ProductName = product.Name, Quantity = quantity, UnitPrice = product.Price }); }
//         return $"Added {quantity}x {product.Name} to cart.";
//     }
//
//     [KernelFunction("get_cart")]
//     public object GetCart()
//     {
//         if (_userContext.ShoppingCart.Count == 0) return "Shopping cart is empty.";
//         return new { Items = _userContext.ShoppingCart.Select(i => new { i.ProductName, i.Quantity, i.UnitPrice, Subtotal = i.Quantity * i.UnitPrice }), Total = _userContext.ShoppingCart.Sum(i => i.Quantity * i.UnitPrice) };
//     }
//
//     [KernelFunction("remove_from_cart")]
//     public string RemoveFromCart(int productId)
//     {
//         var item = _userContext.ShoppingCart.FirstOrDefault(i => i.ProductId == productId);
//         if (item is null) return "Product not found in cart.";
//         _userContext.ShoppingCart.Remove(item);
//         return $"Removed {item.ProductName} from cart.";
//     }
//
//     [KernelFunction("confirm_order")]
//     public string ConfirmOrder()
//     {
//         if (_userContext.ShoppingCart.Count == 0) return "Cannot confirm order — shopping cart is empty.";
//         var total = _userContext.ShoppingCart.Sum(i => i.Quantity * i.UnitPrice);
//         var itemCount = _userContext.ShoppingCart.Sum(i => i.Quantity);
//         var orderId = $"ORD-{DateTime.UtcNow:yyyyMMddHHmmss}";
//         _userContext.ShoppingCart.Clear();
//         return $"Order {orderId} confirmed! {itemCount} item(s), total: ${total:F2}. Confirmation sent to {_userContext.Email}.";
//     }
//
//     [KernelFunction("create_support_ticket")]
//     public string CreateSupportTicket(string subject, string description)
//     {
//         var ticketId = $"TKT-{DateTime.UtcNow:yyyyMMddHHmmss}";
//         return $"Support ticket {ticketId} created for {_userContext.FirstName} {_userContext.LastName}. Subject: '{subject}'. We will respond to {_userContext.Email} within 24 hours.";
//     }
//
//     [KernelFunction("get_support_tickets")]
//     public string GetSupportTickets()
//     {
//         return $"No open support tickets found for {_userContext.Email}.";
//     }
// }
