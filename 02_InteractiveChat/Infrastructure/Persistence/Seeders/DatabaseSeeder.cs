namespace _02_InteractiveChat.Infrastructure.Persistence.Seeders;

public class DatabaseSeeder(IEnumerable<ISeeder> seeders)
{
    public async Task SeedAsync(TechShopDbContext dbContext, CancellationToken cancellationToken = default)
    {
        foreach (var seeder in seeders)
        {
            await seeder.SeedAsync(dbContext, cancellationToken);
        }
    }
}
