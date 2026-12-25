using System.Linq.Expressions;
using TireCo.Core.Dtos;
using TireCo.Core.Entities;
using TireCo.Core.Enums;

namespace TireCo.Core.Services;

// Shared query pieces, so the stock-status rule and the movement shape exist once.
internal static class Queries
{
    // SQL twin of Product.GetStockStatus(): keep the two in step (a test compares them).
    public static IQueryable<Product> WithStatus(this IQueryable<Product> products, StockStatus status) => status switch
    {
        StockStatus.OutOfStock => products.Where(p => p.QuantityOnHand == 0),
        StockStatus.LowStock => products.Where(p => p.QuantityOnHand > 0 && p.QuantityOnHand < p.MinimumStockLevel),
        _ => products.Where(p => p.QuantityOnHand > 0 && p.QuantityOnHand >= p.MinimumStockLevel),
    };

    // Active products that are low or out of stock.
    public static IQueryable<Product> NeedingStock(this IQueryable<Product> products) =>
        products.Where(p => p.IsActive && (p.QuantityOnHand == 0 || p.QuantityOnHand < p.MinimumStockLevel));

    public static ProductListItem ToListItem(this Product p) => new(p.ProductId, p.Code, p.Name, p.Category.Name,
        p.Unit.Abbreviation, p.UnitPrice, p.QuantityOnHand, p.MinimumStockLevel, p.GetStockStatus(), p.IsActive);

    public static readonly Expression<Func<StockMovement, MovementDto>> ToMovementDto = m => new MovementDto(
        m.MovementId, m.ProductId, m.Product.Code, m.Product.Name, m.UserId, m.User.FullName, m.JobId, m.MovementType,
        m.Quantity, m.UnitPrice, m.MovementDate, m.Reason, m.DeliveryNoteNo, m.SupplierName);

    // Inclusive range of garage days on MovementDate, which is stored in UTC.
    // shortcut: the garage's day is the server's local day; needs a time zone setting if the server moves abroad.
    public static IQueryable<StockMovement> InRange(this IQueryable<StockMovement> movements, DateTime? from, DateTime? to)
    {
        if (from is { } f) movements = movements.Where(m => m.MovementDate >= f.Date.ToUniversalTime());
        if (to is { } t) movements = movements.Where(m => m.MovementDate < t.Date.AddDays(1).ToUniversalTime());
        return movements;
    }
}
