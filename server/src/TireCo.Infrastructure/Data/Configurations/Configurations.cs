using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TireCo.Core.Entities;
using TireCo.Core.Interfaces;

namespace TireCo.Infrastructure.Data.Configurations;

// One configuration class per table. Every foreign key restricts deletes.

public class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> b)
    {
        b.ToTable("Role");
        b.HasKey(r => r.RoleId);
        b.Property(r => r.RoleName).HasMaxLength(50).IsRequired();
        b.HasIndex(r => r.RoleName).IsUnique();
        b.HasData(
            new Role { RoleId = 1, RoleName = "Administrator" },
            new Role { RoleId = 2, RoleName = "Inventory Manager" },
            new Role { RoleId = 3, RoleName = "Storekeeper" });
    }
}

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> b)
    {
        b.ToTable("User");
        b.HasKey(u => u.UserId);
        b.Property(u => u.FullName).HasMaxLength(100).IsRequired();
        b.Property(u => u.Username).HasMaxLength(50).IsRequired();
        b.Property(u => u.PasswordHash).HasMaxLength(256).IsRequired();
        // ValueGeneratedNever: otherwise EF omits IsActive = false and the DB default (true) would win.
        b.Property(u => u.IsActive).HasDefaultValue(true).ValueGeneratedNever();
        b.Property(u => u.FailedLoginCount).HasDefaultValue(0);
        b.Property(u => u.IsLocked).HasDefaultValue(false);
        b.HasIndex(u => u.Username).IsUnique();
        b.HasOne(u => u.Role).WithMany().HasForeignKey(u => u.RoleId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> b)
    {
        b.ToTable("Category");
        b.HasKey(c => c.CategoryId);
        b.Property(c => c.Name).HasMaxLength(100).IsRequired();
        b.HasIndex(c => c.Name).IsUnique();
    }
}

public class UnitConfiguration : IEntityTypeConfiguration<Unit>
{
    public void Configure(EntityTypeBuilder<Unit> b)
    {
        b.ToTable("Unit");
        b.HasKey(u => u.UnitId);
        b.Property(u => u.Name).HasMaxLength(50).IsRequired();
        b.Property(u => u.Abbreviation).HasMaxLength(10).IsRequired();
        b.HasIndex(u => u.Name).IsUnique();
        b.HasIndex(u => u.Abbreviation).IsUnique();
        b.HasData(
            new Unit { UnitId = 1, Name = "Piece", Abbreviation = "pc" },
            new Unit { UnitId = 2, Name = "Set", Abbreviation = "set" },
            new Unit { UnitId = 3, Name = "Litre", Abbreviation = "L" },
            new Unit { UnitId = 4, Name = "Bottle", Abbreviation = "btl" });
    }
}

public class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> b)
    {
        b.ToTable("Product", t =>
        {
            t.HasCheckConstraint("CK_Product_UnitPrice", "[UnitPrice] >= 0");
            t.HasCheckConstraint("CK_Product_QuantityOnHand", "[QuantityOnHand] >= 0");
            t.HasCheckConstraint("CK_Product_MinimumStockLevel", "[MinimumStockLevel] >= 0");
        });
        b.HasKey(p => p.ProductId);
        b.Property(p => p.Code).HasMaxLength(30).IsRequired();
        b.Property(p => p.Name).HasMaxLength(150).IsRequired();
        b.Property(p => p.UnitPrice).HasPrecision(10, 2);
        b.Property(p => p.Description).HasMaxLength(500);
        b.Property(p => p.IsActive).HasDefaultValue(true).ValueGeneratedNever();
        // Two parallel stock-outs of the last unit: the second save fails (409) instead of going negative.
        b.Property(p => p.QuantityOnHand).IsConcurrencyToken();
        b.HasIndex(p => p.Code).IsUnique();
        b.HasIndex(p => p.Name);
        b.HasOne(p => p.Category).WithMany().HasForeignKey(p => p.CategoryId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(p => p.Unit).WithMany().HasForeignKey(p => p.UnitId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class StockMovementConfiguration : IEntityTypeConfiguration<StockMovement>
{
    public void Configure(EntityTypeBuilder<StockMovement> b)
    {
        b.ToTable("StockMovement", t =>
        {
            t.HasCheckConstraint("CK_StockMovement_Type", "[MovementType] IN ('StockIn','StockOut','Adjustment')");
            t.HasCheckConstraint("CK_StockMovement_Quantity", "[Quantity] <> 0");
            t.HasCheckConstraint("CK_StockMovement_UnitPrice", "[UnitPrice] >= 0");
        });
        b.HasKey(m => m.MovementId);
        b.Property(m => m.MovementType).HasConversion<string>().HasMaxLength(20);
        b.Property(m => m.UnitPrice).HasPrecision(10, 2);
        b.Property(m => m.Reason).HasMaxLength(200);
        b.Property(m => m.DeliveryNoteNo).HasMaxLength(50);
        b.Property(m => m.SupplierName).HasMaxLength(100);
        b.HasIndex(m => m.MovementDate);
        b.HasIndex(m => m.ProductId);
        b.HasIndex(m => m.JobId);
        b.HasOne(m => m.Product).WithMany().HasForeignKey(m => m.ProductId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(m => m.User).WithMany().HasForeignKey(m => m.UserId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(m => m.Job).WithMany(j => j.Movements).HasForeignKey(m => m.JobId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class VehicleJobConfiguration : IEntityTypeConfiguration<VehicleJob>
{
    public void Configure(EntityTypeBuilder<VehicleJob> b)
    {
        b.ToTable("VehicleJob", t => t.HasCheckConstraint("CK_VehicleJob_Status", "[Status] IN ('Open','Closed')"));
        b.HasKey(j => j.JobId);
        b.Property(j => j.JobNumber).HasMaxLength(20).IsRequired();
        b.Property(j => j.PlateNumber).HasMaxLength(20).IsRequired();
        b.Property(j => j.Make).HasMaxLength(50).IsRequired();
        b.Property(j => j.Model).HasMaxLength(50).IsRequired();
        b.Property(j => j.Status).HasConversion<string>().HasMaxLength(10);
        b.HasIndex(j => j.JobNumber).IsUnique();
        b.HasOne(j => j.OpenedBy).WithMany().HasForeignKey(j => j.OpenedByUserId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class AppSettingConfiguration : IEntityTypeConfiguration<AppSetting>
{
    public void Configure(EntityTypeBuilder<AppSetting> b)
    {
        b.ToTable("AppSetting");
        b.HasKey(s => s.SettingKey);
        b.Property(s => s.SettingKey).HasMaxLength(50);
        b.Property(s => s.SettingValue).HasMaxLength(200).IsRequired();
        b.HasOne<User>().WithMany().HasForeignKey(s => s.UpdatedByUserId).OnDelete(DeleteBehavior.Restrict);
        b.HasData(
            new AppSetting { SettingKey = SettingKeys.GarageName, SettingValue = "TireCo" },
            new AppSetting { SettingKey = SettingKeys.Currency, SettingValue = "JOD" },
            new AppSetting { SettingKey = SettingKeys.DefaultMinimumStockLevel, SettingValue = "5" },
            new AppSetting { SettingKey = SettingKeys.PasswordMinLength, SettingValue = "8" },
            new AppSetting { SettingKey = SettingKeys.LockoutLimit, SettingValue = "5" },
            new AppSetting { SettingKey = SettingKeys.SessionTimeoutMinutes, SettingValue = "20" });
    }
}
