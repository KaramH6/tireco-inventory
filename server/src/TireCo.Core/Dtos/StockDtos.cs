using System.ComponentModel.DataAnnotations;
using TireCo.Core.Enums;

namespace TireCo.Core.Dtos;

public record StockInRequest(
    int ProductId,
    [Range(1, int.MaxValue)] int Quantity,
    DateTime? MovementDate,
    [StringLength(100)] string? SupplierName,
    [StringLength(50)] string? DeliveryNoteNo);

public record StockOutRequest(int ProductId, [Range(1, int.MaxValue)] int Quantity, [Required, StringLength(200)] string Reason);

// The service saves CountedQuantity - QuantityOnHand as the movement quantity.
public record AdjustmentRequest(int ProductId, [Range(0, int.MaxValue)] int CountedQuantity, [Required, StringLength(200)] string Reason);

public record MovementQuery(int ProductId, [Range(1, int.MaxValue)] int Page = 1, [Range(1, 100)] int PageSize = 20);

public record MovementDto(int MovementId, int ProductId, string ProductCode, string ProductName, int UserId, string UserName,
    int? JobId, MovementType MovementType, int Quantity, decimal UnitPrice, DateTime MovementDate,
    string? Reason, string? DeliveryNoteNo, string? SupplierName);

public record MovementResult(MovementDto Movement, int NewQuantityOnHand);
