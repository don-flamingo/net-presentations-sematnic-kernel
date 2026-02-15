namespace _03_AgenticChat.Domain;

public record ShoppingCartItemDto(Guid ProductId, string ProductName, int Quantity, decimal UnitPrice, decimal Subtotal);
