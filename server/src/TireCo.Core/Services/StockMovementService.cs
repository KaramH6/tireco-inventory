using Microsoft.EntityFrameworkCore;
using TireCo.Core.Dtos;
using TireCo.Core.Entities;
using TireCo.Core.Enums;
using TireCo.Core.Exceptions;
using TireCo.Core.Interfaces;

namespace TireCo.Core.Services;

public class StockMovementService(IDataAccess db) : IStockMovementService
{
    public Task<MovementResult> StockInAsync(int userId, StockInRequest r, CancellationToken ct) =>
        RecordAsync(r.ProductId, ct, _ => new()
        {
            UserId = userId, MovementType = MovementType.StockIn, Quantity = r.Quantity,
            MovementDate = r.MovementDate ?? default, SupplierName = r.SupplierName, DeliveryNoteNo = r.DeliveryNoteNo,
        });

    public Task<MovementResult> StockOutAsync(int userId, StockOutRequest r, CancellationToken ct) =>
        RecordAsync(r.ProductId, ct, _ => new()
            { UserId = userId, MovementType = MovementType.StockOut, Quantity = -r.Quantity, Reason = r.Reason });

    public Task<MovementResult> AdjustAsync(int userId, AdjustmentRequest r, CancellationToken ct) =>
        RecordAsync(r.ProductId, ct, product =>
        {
            var difference = r.CountedQuantity - product.QuantityOnHand;
            if (difference == 0)
                throw new BusinessRuleException("Counted quantity equals the stock on hand.", nameof(r.CountedQuantity));
            return new() { UserId = userId, MovementType = MovementType.Adjustment, Quantity = difference, Reason = r.Reason };
        });

    public async Task<PagedResult<MovementDto>> ListAsync(MovementQuery q, CancellationToken ct)
    {
        var movements = db.StockMovements.AsNoTracking().Where(m => m.ProductId == q.ProductId);
        var items = await movements.OrderByDescending(m => m.MovementDate).ThenByDescending(m => m.MovementId)
            .Skip((q.Page - 1) * q.PageSize).Take(q.PageSize).Select(Queries.ToMovementDto).ToListAsync(ct);
        return new(items, q.Page, q.PageSize, await movements.CountAsync(ct));
    }

    public void Apply(Product product, StockMovement movement)
    {
        movement.Product = product;
        movement.UnitPrice = product.UnitPrice;
        if (movement.MovementDate == default) movement.MovementDate = DateTime.UtcNow;
        product.ApplyMovement(movement);
        db.StockMovements.Add(movement);
    }

    private async Task<MovementResult> RecordAsync(int productId, CancellationToken ct, Func<Product, StockMovement> build)
    {
        var product = await db.Products.SingleOrDefaultAsync(p => p.ProductId == productId, ct)
            ?? throw new NotFoundException("Product not found.");
        if (!product.IsActive) throw new BusinessRuleException("Product is inactive.", "ProductId");

        var movement = build(product);
        Apply(product, movement);
        await db.SaveChangesAsync(ct);   // movement and product quantity stored together
        var dto = await db.StockMovements.AsNoTracking().Where(m => m.MovementId == movement.MovementId)
            .Select(Queries.ToMovementDto).SingleAsync(ct);
        return new(dto, product.QuantityOnHand);
    }
}
