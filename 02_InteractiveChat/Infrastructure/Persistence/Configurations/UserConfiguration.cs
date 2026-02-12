using System.Text.Json;
using _02_InteractiveChat.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace _02_InteractiveChat.Infrastructure.Persistence.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.HasKey(u => u.Id);
        builder.Property(u => u.FirstName).IsRequired();
        builder.Property(u => u.LastName).IsRequired();
        builder.Property(u => u.Email).IsRequired();

        builder.Property(u => u.ShoppingCart)
            .HasColumnType("jsonb")
            .HasConversion(
                new ValueConverter<List<ShoppingCartItem>, string>(
                    v => JsonSerializer.Serialize(v, JsonOptions),
                    v => JsonSerializer.Deserialize<List<ShoppingCartItem>>(v, JsonOptions) ?? new List<ShoppingCartItem>()),
                new ValueComparer<List<ShoppingCartItem>>(
                    (c1, c2) => JsonSerializer.Serialize(c1, JsonOptions) == JsonSerializer.Serialize(c2, JsonOptions),
                    c => JsonSerializer.Serialize(c, JsonOptions).GetHashCode(),
                    c => JsonSerializer.Deserialize<List<ShoppingCartItem>>(JsonSerializer.Serialize(c, JsonOptions), JsonOptions)!));
    }
}
