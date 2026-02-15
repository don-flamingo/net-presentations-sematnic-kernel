using _03_AgenticChat.Infrastructure.Persistence.Seeders;
using Microsoft.EntityFrameworkCore;

namespace _03_AgenticChat.Infrastructure.Persistence;

public class DatabaseInitializer(TechShopDbContext dbContext, DatabaseSeeder seeder)
{
    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await dbContext.Database.MigrateAsync(cancellationToken);
        await seeder.SeedAsync(dbContext, cancellationToken);
    }
}
