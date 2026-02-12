using _02_InteractiveChat.Domain;
using Microsoft.EntityFrameworkCore;

namespace _02_InteractiveChat.Infrastructure.Persistence.Seeders;

public class ProductSeeder : ISeeder
{
    public async Task SeedAsync(TechShopDbContext dbContext, CancellationToken cancellationToken = default)
    {
        if (await dbContext.Products.AnyAsync(cancellationToken))
            return;

        var products = new[]
        {
            Product.Create("NVIDIA GeForce RTX 4090", "GPU", 1599.99m, 5, "24GB GDDR6X, top-tier gaming and AI performance"),
            Product.Create("AMD Ryzen 9 7950X", "CPU", 549.99m, 12, "16 cores, 32 threads, 5.7GHz boost clock"),
            Product.Create("Intel Core i7-14700K", "CPU", 399.99m, 20, "20 cores (8P+12E), 5.6GHz boost clock"),
            Product.Create("Corsair Vengeance DDR5 32GB (2x16GB)", "RAM", 109.99m, 50, "DDR5-6000 CL30, Intel XMP 3.0 ready"),
            Product.Create("Samsung 990 Pro 2TB NVMe SSD", "Storage", 169.99m, 30, "PCIe 4.0 x4, 7450/6900 MB/s read/write"),
            Product.Create("ASUS ROG Strix Z790-E", "Motherboard", 399.99m, 8, "LGA 1700, DDR5, WiFi 6E, PCIe 5.0"),
            Product.Create("Lenovo ThinkPad X1 Carbon Gen 12", "Laptop", 1449.99m, 10, "Intel Ultra 7, 16GB RAM, 512GB SSD, 14\" 2.8K OLED"),
            Product.Create("ASUS ROG Zephyrus G16", "Laptop", 1999.99m, 6, "Intel i9-14900HX, RTX 4070, 16\" QHD+ 240Hz"),
            Product.Create("Corsair RM850x PSU", "PSU", 139.99m, 25, "850W, 80+ Gold, fully modular, ATX 3.0"),
            Product.Create("NZXT H7 Flow Mid-Tower Case", "Case", 129.99m, 15, "ATX, tempered glass, optimized airflow"),
        };

        dbContext.Products.AddRange(products);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
