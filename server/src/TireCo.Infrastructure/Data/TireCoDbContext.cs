using Microsoft.EntityFrameworkCore;
using TireCo.Core.Entities;
using TireCo.Core.Interfaces;

namespace TireCo.Infrastructure.Data;

public class TireCoDbContext(DbContextOptions<TireCoDbContext> options) : DbContext(options), IDataAccess
{
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Unit> Units => Set<Unit>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();
    public DbSet<VehicleJob> VehicleJobs => Set<VehicleJob>();
    public DbSet<AppSetting> AppSettings => Set<AppSetting>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(TireCoDbContext).Assembly);
}
