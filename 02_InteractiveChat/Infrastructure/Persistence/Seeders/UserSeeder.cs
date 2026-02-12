using _02_InteractiveChat.Domain;
using Microsoft.EntityFrameworkCore;

namespace _02_InteractiveChat.Infrastructure.Persistence.Seeders;

public class UserSeeder : ISeeder
{
    public async Task SeedAsync(TechShopDbContext dbContext, CancellationToken cancellationToken = default)
    {
        if (await dbContext.Users.AnyAsync(cancellationToken))
            return;

        var user = User.Create("Patryk", "Roguszewski", "patryk@techhaven.com");
        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
