using _02_InteractiveChat.Domain;
using Microsoft.EntityFrameworkCore;

namespace _02_InteractiveChat.Infrastructure.Persistence;

public class TechShopDbContext(DbContextOptions<TechShopDbContext> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<User> Users => Set<User>();
    public DbSet<ChatSession> ChatSessions => Set<ChatSession>();
    public DbSet<SupportTicket> SupportTickets => Set<SupportTicket>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(TechShopDbContext).Assembly);
    }
}
