namespace _03_AgenticChat.Infrastructure.Persistence.Seeders;

public interface ISeeder
{
    Task SeedAsync(TechShopDbContext dbContext, CancellationToken cancellationToken = default);
}
