using _02_InteractiveChat.Domain;
using Microsoft.EntityFrameworkCore;

namespace _02_InteractiveChat.Infrastructure.Persistence.Seeders;

public class UserSeeder : ISeeder
{
    public static readonly Guid DefaultUserId = Guid.Parse("a1b2c3d4-e5f6-7890-abcd-ef1234567890");

    public async Task SeedAsync(TechShopDbContext dbContext, CancellationToken cancellationToken = default)
    {
        if (await dbContext.Users.AnyAsync(cancellationToken))
            return;

        var user = User.Create("Patryk", "Roguszewski", "patryk@techhaven.com", DefaultUserId);
        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
