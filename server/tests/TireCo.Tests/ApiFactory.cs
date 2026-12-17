using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using TireCo.Core.Entities;
using Microsoft.EntityFrameworkCore;
using TireCo.Infrastructure.Data;

namespace TireCo.Tests;

// Starts the real API against a real SQL Server database, recreated once per test class.
public class ApiFactory : WebApplicationFactory<Program>
{
    public const string Password = "Test-Password-1";

    private static readonly string Connection = Environment.GetEnvironmentVariable("TIRECO_TEST_CONNECTION")
        ?? "Server=(localdb)\\MSSQLLocalDB;Database=TireCo_Test;Trusted_Connection=True;TrustServerCertificate=True";

    public ApiFactory()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TireCoDbContext>();
        db.Database.EnsureDeleted();
        db.Database.Migrate();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:TireCo", Connection);
        builder.UseSetting("Jwt:Key", "test-only-signing-key-test-only-signing-key");
    }

    // Each test gets its own user, so lockout tests never affect each other.
    public async Task<string> CreateUserAsync(int roleId = 3, bool isActive = true)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TireCoDbContext>();
        var user = new User { RoleId = roleId, FullName = "Test User", Username = "u" + Guid.NewGuid().ToString("N")[..12], IsActive = isActive };
        user.PasswordHash = new PasswordHasher<User>().HashPassword(user, Password);
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user.Username;
    }
}
