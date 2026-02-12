using System.Text.Json.Serialization;

namespace _02_InteractiveChat.Domain;

public class ShoppingCartItem
{
    [JsonInclude]
    public Guid ProductId { get; private set; }

    [JsonInclude]
    public string ProductName { get; private set; } = string.Empty;

    [JsonInclude]
    public int Quantity { get; private set; }

    [JsonInclude]
    public decimal UnitPrice { get; private set; }

    private ShoppingCartItem() { }

    public static ShoppingCartItem Create(Guid productId, string productName, int quantity, decimal unitPrice)
    {
        return new ShoppingCartItem
        {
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
