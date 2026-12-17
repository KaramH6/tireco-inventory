using TireCo.Core.Enums;
using TireCo.Core.Exceptions;

namespace TireCo.Core.Entities;

// Roles are data (Role table), not subclasses: authorization uses the role claim.
public class Role
{
    public int RoleId { get; set; }
    public string RoleName { get; set; } = "";
}

public class User
{
    public int UserId { get; set; }
    public int RoleId { get; set; }
    public Role Role { get; set; } = null!;
    public string FullName { get; set; } = "";
    public string Username { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public bool IsActive { get; set; } = true;
    public int FailedLoginCount { get; set; }
    public bool IsLocked { get; set; }
}

public class Category
{
    public int CategoryId { get; set; }
    public string Name { get; set; } = "";
}

public class Unit
{
    public int UnitId { get; set; }
    public string Name { get; set; } = "";
    public string Abbreviation { get; set; } = "";
}

public class AppSetting
{
    public string SettingKey { get; set; } = "";
    public string SettingValue { get; set; } = "";
    public int? UpdatedByUserId { get; set; }
}

public class Product
{
    public int ProductId { get; set; }
    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;
    public int UnitId { get; set; }
    public Unit Unit { get; set; } = null!;
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public decimal UnitPrice { get; set; }
    public int QuantityOnHand { get; set; }
    public int MinimumStockLevel { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;

    public StockStatus GetStockStatus() =>
        QuantityOnHand == 0 ? StockStatus.OutOfStock
        : IsBelowMinimum() ? StockStatus.LowStock
        : StockStatus.InStock;

    public bool IsBelowMinimum() => QuantityOnHand < MinimumStockLevel;

    // The movement's Quantity is signed, so one rule covers in, out and adjustments.
    public void ApplyMovement(StockMovement movement)
    {
        var result = (long)QuantityOnHand + movement.Quantity;   // long so a huge stock-in cannot wrap around
        if (result < 0)
            throw new BusinessRuleException($"Only {QuantityOnHand} in stock.", "quantity");
        if (result > int.MaxValue)
            throw new BusinessRuleException("Quantity on hand would be too large.", "quantity");
        QuantityOnHand = (int)result;
    }
}

public class StockMovement
{
    public int MovementId { get; set; }
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public int? JobId { get; set; }
    public VehicleJob? Job { get; set; }
    public MovementType MovementType { get; set; }
    public int Quantity { get; set; }   // StockIn +, StockOut -, Adjustment +/-
    public decimal UnitPrice { get; set; }
    public DateTime MovementDate { get; set; }
    public string? Reason { get; set; }
    public string? DeliveryNoteNo { get; set; }
    public string? SupplierName { get; set; }
}

public class VehicleJob
{
    public int JobId { get; set; }
    public int OpenedByUserId { get; set; }
    public User OpenedBy { get; set; } = null!;
    public string JobNumber { get; set; } = "";
    public string PlateNumber { get; set; } = "";
    public string Make { get; set; } = "";
    public string Model { get; set; } = "";
    public DateTime DateOpened { get; set; }
    public DateTime? DateClosed { get; set; }
    public JobStatus Status { get; set; } = JobStatus.Open;
    public List<StockMovement> Movements { get; set; } = [];

    public void Close()
    {
        if (Status == JobStatus.Closed) throw new BusinessRuleException("Job is already closed.");
        Status = JobStatus.Closed;
        DateClosed = DateTime.UtcNow;
    }

    // Parts are StockOut movements (negative), priced when issued.
    public decimal GetTotalPartsCost() =>
        Movements.Where(m => m.MovementType == MovementType.StockOut).Sum(m => -m.Quantity * m.UnitPrice);
}
