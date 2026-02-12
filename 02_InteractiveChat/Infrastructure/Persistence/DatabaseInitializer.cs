using _02_InteractiveChat.Infrastructure.Persistence.Seeders;
using Microsoft.EntityFrameworkCore;

namespace _02_InteractiveChat.Infrastructure.Persistence;

public class DatabaseInitializer(TechShopDbContext dbContext, DatabaseSeeder seeder)
{
    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await dbContext.Database.MigrateAsync(cancellationToken);
        await seeder.SeedAsync(dbContext, cancellationToken);
    }
}
