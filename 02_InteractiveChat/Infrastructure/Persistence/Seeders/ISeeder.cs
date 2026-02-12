namespace _02_InteractiveChat.Infrastructure.Persistence.Seeders;

public interface ISeeder
{
    Task SeedAsync(TechShopDbContext dbContext, CancellationToken cancellationToken = default);
}
