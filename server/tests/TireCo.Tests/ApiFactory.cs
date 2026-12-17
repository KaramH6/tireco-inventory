using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using System.Net.Http.Json;
using TireCo.Core.Dtos;
using TireCo.Core.Entities;
using Microsoft.EntityFrameworkCore;
using TireCo.Infrastructure.Data;

namespace TireCo.Tests;

// Starts the real API against a real SQL Server database, recreated once per test class.
public class ApiFactory : WebApplicationFactory<Program>
{
    public const string Password = "Test-Password-1";

    // One database per test class, so classes can run in parallel.
    private readonly string connection = UniqueDatabase(Environment.GetEnvironmentVariable("TIRECO_TEST_CONNECTION")
        ?? "Server=(localdb)\\MSSQLLocalDB;Database=TireCo_Test;Trusted_Connection=True;TrustServerCertificate=True");

    private static string UniqueDatabase(string connectionString)
    {
        var builder = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(connectionString);
        builder.InitialCatalog += "_" + Guid.NewGuid().ToString("N")[..8];
        return builder.ConnectionString;
    }

    public ApiFactory()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TireCoDbContext>();
        db.Database.EnsureDeleted();
        db.Database.Migrate();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            using var db = new TireCoDbContext(new DbContextOptionsBuilder<TireCoDbContext>().UseSqlServer(connection).Options);
            db.Database.EnsureDeleted();
        }
        base.Dispose(disposing);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // The generated test manifest breaks when the repo path contains an apostrophe, so find the API folder ourselves.
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (!Directory.Exists(Path.Combine(dir.FullName, "src", "TireCo.Api"))) dir = dir.Parent!;
        builder.UseContentRoot(Path.Combine(dir.FullName, "src", "TireCo.Api"));
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:TireCo", connection);
        builder.UseSetting("Jwt:Key", "test-only-signing-key-test-only-signing-key");
    }

    public const int Admin = 1, Manager = 2, Storekeeper = 3;

    // A client already signed in (through the real login endpoint) as a fresh user of the given role.
    public async Task<HttpClient> ClientAsync(int roleId)
    {
        var client = CreateClient();
        var login = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(await CreateUserAsync(roleId), Password));
        client.DefaultRequestHeaders.Authorization = new("Bearer", (await login.Content.ReadFromJsonAsync<AuthResponse>())!.Token);
        return client;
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
