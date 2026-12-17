using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TireCo.Core.Entities;
using TireCo.Core.Enums;

namespace TireCo.Infrastructure.Data.Seed;

// Development only. Demo data is made up; the password comes from configuration, never from Git.
public static class DevelopmentSeeder
{
    public static async Task SeedAsync(TireCoDbContext db, IPasswordHasher<User> hasher, string demoPassword)
    {
        if (await db.Users.AnyAsync()) return;

        User NewUser(int roleId, string name, string username)
        {
            var user = new User { RoleId = roleId, FullName = name, Username = username };
            user.PasswordHash = hasher.HashPassword(user, demoPassword);
            return user;
        }
        var admin = NewUser(1, "Demo Administrator", "admin");
        var manager = NewUser(2, "Demo Manager", "manager");
        db.Users.AddRange(admin, manager, NewUser(3, "Demo Storekeeper", "storekeeper"));

        var categories = new[] { "Tyres", "Brakes", "Fluids", "Filters", "Electrical", "Accessories" }
            .ToDictionary(n => n, n => new Category { Name = n });
        db.Categories.AddRange(categories.Values);

        // (code, name, category, unitId, price, quantity, minimum)
        var products = new (string, string, string, int, decimal, int, int)[]
        {
            ("OIL-5W30-04", "Engine Oil 5W-30 4L", "Fluids", 4, 18.50m, 24, 10),
            ("OIL-10W40-04", "Engine Oil 10W-40 4L", "Fluids", 4, 15.00m, 3, 10),
            ("OIL-GEAR-01", "Gear Oil 1L", "Fluids", 3, 6.25m, 12, 5),
            ("FLD-COOL-05", "Coolant 5L", "Fluids", 3, 9.90m, 0, 4),
            ("BRK-PAD-014", "Front Brake Pads Set", "Brakes", 2, 32.00m, 4, 8),
            ("BRK-DSC-021", "Brake Disc Front", "Brakes", 1, 41.75m, 10, 4),
            ("BRK-FLD-01", "Brake Fluid DOT4 1L", "Fluids", 3, 5.50m, 18, 6),
            ("FLT-AIR-022", "Air Filter", "Filters", 1, 7.80m, 30, 10),
            ("FLT-OIL-011", "Oil Filter", "Filters", 1, 4.20m, 2, 12),
            ("FLT-CAB-005", "Cabin Filter", "Filters", 1, 6.10m, 15, 6),
            ("TYR-205-55R16", "Tyre 205/55 R16", "Tyres", 1, 58.00m, 16, 8),
            ("TYR-195-65R15", "Tyre 195/65 R15", "Tyres", 1, 49.50m, 6, 8),
            ("TYR-225-45R17", "Tyre 225/45 R17", "Tyres", 1, 72.00m, 9, 4),
            ("BAT-12V-60", "Battery 12V 60Ah", "Electrical", 1, 64.00m, 5, 3),
            ("BAT-12V-45", "Battery 12V 45Ah", "Electrical", 1, 52.00m, 0, 3),
            ("ELC-SPK-004", "Spark Plug Set", "Electrical", 2, 14.30m, 20, 8),
            ("ELC-BLB-H7", "Headlight Bulb H7", "Electrical", 1, 3.75m, 40, 15),
            ("WIP-BLD-24", "Wiper Blade 24in", "Accessories", 1, 5.40m, 7, 10),
            ("ACC-MAT-01", "Floor Mat Set", "Accessories", 2, 12.00m, 11, 4),
            ("ACC-CLN-01", "Wheel Cleaner 500ml", "Accessories", 4, 4.90m, 25, 6),
        };
        foreach (var (code, name, category, unitId, price, quantity, minimum) in products)
        {
            var product = new Product
            {
                Code = code, Name = name, Category = categories[category], UnitId = unitId,
                UnitPrice = price, QuantityOnHand = quantity, MinimumStockLevel = minimum,
            };
            db.Products.Add(product);
            // Every quantity has a movement behind it, so SUM(movements) = QuantityOnHand.
            if (quantity > 0)
                db.StockMovements.Add(new StockMovement
                {
                    Product = product, User = manager, MovementType = MovementType.StockIn, Quantity = quantity,
                    UnitPrice = price, MovementDate = DateTime.UtcNow, Reason = "Opening stock",
                });
        }
        await db.SaveChangesAsync();
    }
}
