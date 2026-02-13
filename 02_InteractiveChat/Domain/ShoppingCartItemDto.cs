namespace _02_InteractiveChat.Domain;

public record ShoppingCartItemDto(Guid ProductId, string ProductName, int Quantity, decimal UnitPrice, decimal Subtotal);
