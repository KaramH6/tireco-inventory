using Microsoft.EntityFrameworkCore;
using TireCo.Core.Dtos;
using TireCo.Core.Entities;

namespace TireCo.Core.Interfaces;

public interface IDataAccess
{
    DbSet<Role> Roles { get; }
    DbSet<User> Users { get; }
    DbSet<Category> Categories { get; }
    DbSet<Unit> Units { get; }
    DbSet<Product> Products { get; }
    DbSet<StockMovement> StockMovements { get; }
    DbSet<VehicleJob> VehicleJobs { get; }
    DbSet<AppSetting> AppSettings { get; }
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}

// Implemented in the Api project, so Core does not depend on JWT libraries.
public interface ITokenIssuer
{
    (string Token, DateTime ExpiresAt) Issue(User user, int lifetimeMinutes);
}

public interface IAuthService
{
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct);
    Task<AuthResponse> RefreshAsync(int userId, CancellationToken ct);
    Task<CurrentUser> GetCurrentUserAsync(int userId, CancellationToken ct);
    Task ChangePasswordAsync(int userId, ChangePasswordRequest request, CancellationToken ct);
}
