using Custom_Bakery___Florist_Pre_Order.Data;
using Custom_Bakery___Florist_Pre_Order.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
namespace Custom_Bakery___Florist_Pre_Order.Services;
public static class SampleData
{
    public static async Task InitializeAsync(AppDbContext db, IConfiguration config)
    {
        if (config.GetValue<bool>("SeedSampleCatalog") && !await db.Products.AnyAsync())
        {
            var cakes = new ProductCategory { CategoryName = "Cakes" };
            var flowers = new ProductCategory { CategoryName = "Bouquets" };
            db.AddRange(cakes, flowers); await db.SaveChangesAsync();
            db.Products.AddRange(
                new Product { CategoryID = cakes.CategoryID, ProductName = "Blush celebration cake", Price = 85, Description = "A soft, elegant centerpiece. Make it yours with your favourite flavour and finishing touches." },
                new Product { CategoryID = cakes.CategoryID, ProductName = "Chocolate daydream", Price = 95, Description = "Rich layers and a little indulgence, made for birthdays and just-because moments." },
                new Product { CategoryID = flowers.CategoryID, ProductName = "Garden romance", Price = 75, Description = "A joyful arrangement inspired by a freshly picked garden." },
                new Product { CategoryID = flowers.CategoryID, ProductName = "The sunshine bouquet", Price = 65, Description = "A bright little gesture to bring warmth to someone's day." });
            void Group(int category, string name, int min, int max, params (string Name, decimal Price)[] options) =>
                db.ProductOptionGroups.Add(new ProductOptionGroup { CategoryID = category, GroupName = name, MinSelections = min, MaxSelections = max,
                    ProductOptions = options.Select(o => new ProductOption { OptionName = o.Name, Price = o.Price }).ToList() });
            Group(cakes.CategoryID, "Size", 1, 1, ("Small · 6 inch", 0), ("Medium · 8 inch", 25), ("Large · 10 inch", 50));
            Group(cakes.CategoryID, "Flavour", 1, 1, ("Vanilla bean", 0), ("Chocolate", 10), ("Strawberry", 12));
            Group(cakes.CategoryID, "Toppings", 0, 3, ("Fresh berries", 15), ("Chocolate curls", 8), ("Birthday topper", 5), ("Sugar flowers", 12));
            Group(flowers.CategoryID, "Size", 1, 1, ("Petite", 0), ("Classic", 25), ("Grand", 50));
            Group(flowers.CategoryID, "Wrapping", 1, 1, ("Kraft paper", 0), ("Blush wrap", 5), ("Ivory ribbon wrap", 10));
            Group(flowers.CategoryID, "Extras", 0, 3, ("Greeting card", 5), ("Ribbon bow", 8), ("Baby's breath", 12));
            await db.SaveChangesAsync();
        }
        if (config.GetValue<bool>("SeedSampleCatalog") && !await db.TimeSlots.AnyAsync())
        {
            db.TimeSlots.AddRange(new TimeSlot { Name = "Morning", StartTime = new(9,0), EndTime = new(12,0), DefaultCapacity = 5, IsActive = true },
                new TimeSlot { Name = "Afternoon", StartTime = new(13,0), EndTime = new(16,0), DefaultCapacity = 5, IsActive = true },
                new TimeSlot { Name = "Evening", StartTime = new(17,0), EndTime = new(19,0), DefaultCapacity = 5, IsActive = true });
            await db.SaveChangesAsync();
        }
        var name = config["AdminBootstrap:Name"];
        var password = config["AdminBootstrap:Password"];

        Console.WriteLine(name);
        Console.WriteLine(password);

        if (!string.IsNullOrWhiteSpace(name) && !string.IsNullOrWhiteSpace(password))
        {
            if (password.Length < 3) throw new InvalidOperationException("Use an admin password of at least 3 characters.");
            var admin = await db.Admins.SingleOrDefaultAsync(a => a.AdminName == name);
            if (admin == null) { admin = new Admin { AdminName = name, Password = "" }; db.Admins.Add(admin); }
            admin.PasswordHash = new PasswordHasher<Admin>().HashPassword(admin, password);
            admin.Password = "";
            await db.SaveChangesAsync();
        }
    }
}
