namespace _02_InteractiveChat.Domain;

public class ShoppingCartItem
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public Guid ProductId { get; private set; }
    public string ProductName { get; private set; } = string.Empty;
    public int Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }

    private ShoppingCartItem() { }

    public static ShoppingCartItem Create(Guid userId, Guid productId, string productName, int quantity, decimal unitPrice)
    {
        return new ShoppingCartItem
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            ProductId = productId,
            ProductName = productName,
            Quantity = quantity,
            UnitPrice = unitPrice
        };
    }

    public void IncreaseQuantity(int amount)
    {
        Quantity += amount;
    }
}
