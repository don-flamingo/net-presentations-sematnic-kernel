namespace _02_InteractiveChat.Domain;

public class User
{
    public Guid Id { get; private set; }
    public string FirstName { get; private set; } = string.Empty;
    public string LastName { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;

    public List<ShoppingCartItem> ShoppingCart { get; private set; } = [];

    private User() { }

    public static User Create(string firstName, string lastName, string email, Guid? id = null)
    {
        return new User
        {
            Id = id ?? Guid.NewGuid(),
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
    }

    public ShoppingCartItem? RemoveFromCart(Guid productId)
    {
        var item = ShoppingCart.FirstOrDefault(i => i.ProductId == productId);
        if (item is null) return item;

        ShoppingCart.Remove(item);
        return item;
    }

    public void ClearCart()
    {
        ShoppingCart.Clear();
    }
}
