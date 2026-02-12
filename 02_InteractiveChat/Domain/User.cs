using System.Text.Json.Serialization;

namespace _02_InteractiveChat.Domain;

public class User
{
    public Guid Id { get; private set; }
    public string FirstName { get; private set; } = string.Empty;
    public string LastName { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;

    [JsonInclude]
    public List<ShoppingCartItem> ShoppingCart { get; private set; } = [];

    private User() { }

    public static User Create(string firstName, string lastName, string email)
    {
        return new User
        {
            Id = Guid.NewGuid(),
            FirstName = firstName,
            LastName = lastName,
            Email = email,
            ShoppingCart = []
        };
    }

    public void AddToCart(ShoppingCartItem item)
    {
        var existing = ShoppingCart.FirstOrDefault(i => i.ProductId == item.ProductId);
        if (existing is not null)
        {
            existing.IncreaseQuantity(item.Quantity);
        }
        else
        {
            ShoppingCart.Add(item);
        }

        ShoppingCart = ShoppingCart.ToList();
    }

    public bool RemoveFromCart(Guid productId)
    {
        var item = ShoppingCart.FirstOrDefault(i => i.ProductId == productId);
        if (item is null) return false;

        ShoppingCart.Remove(item);
        ShoppingCart = ShoppingCart.ToList();
        return true;
    }

    public void ClearCart()
    {
        ShoppingCart = [];
    }
}
