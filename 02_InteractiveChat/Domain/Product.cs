namespace _02_InteractiveChat.Domain;

public class Product
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Category { get; private set; } = string.Empty;
    public decimal Price { get; private set; }
    public int Stock { get; private set; }
    public string Description { get; private set; } = string.Empty;

    private Product() { }

    public static Product Create(string name, string category, decimal price, int stock, string description)
    {
        return new Product
        {
            Id = Guid.NewGuid(),
            Name = name,
            Category = category,
            Price = price,
            Stock = stock,
            Description = description
        };
    }

    public bool HasSufficientStock(int quantity) => Stock >= quantity;
}
