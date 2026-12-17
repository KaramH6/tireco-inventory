using System.ComponentModel.DataAnnotations;
using TireCo.Core.Enums;

namespace TireCo.Core.Dtos;

public record CategoryDto(int CategoryId, string Name);
public record CategoryRequest([Required, StringLength(100)] string Name);

// Query string of GET /api/products (search and filters arrive in Sprint 5).
public record ProductQuery(string? Search, int? CategoryId, StockStatus? Status, [Range(1, int.MaxValue)] int Page = 1, [Range(1, 100)] int PageSize = 20);

public record ProductListItem(int ProductId, string Code, string Name, string CategoryName, string UnitAbbreviation,
    decimal UnitPrice, int QuantityOnHand, int MinimumStockLevel, StockStatus Status, bool IsActive);

public record ProductDetail(int ProductId, string Code, string Name, int CategoryId, string CategoryName, int UnitId,
    string UnitAbbreviation, decimal UnitPrice, int QuantityOnHand, int MinimumStockLevel, string? Description,
    bool IsActive, StockStatus Status, IReadOnlyList<MovementDto> RecentMovements);

public record CreateProductRequest(
    [Required, StringLength(30)] string Code,
    [Required, StringLength(150)] string Name,
    int CategoryId,
    int UnitId,
    [Range(0, 99999999.99)] decimal UnitPrice,
    [Range(0, int.MaxValue)] int OpeningQuantity,
    [Range(0, int.MaxValue)] int? MinimumStockLevel,   // null = DefaultMinimumStockLevel setting
    [StringLength(500)] string? Description);

// Quantity is not accepted here: it changes only through stock movements.
public record UpdateProductRequest(
    [Required, StringLength(30)] string Code,
    [Required, StringLength(150)] string Name,
    int CategoryId,
    int UnitId,
    [Range(0, 99999999.99)] decimal UnitPrice,
    [Range(0, int.MaxValue)] int MinimumStockLevel,
    [StringLength(500)] string? Description);
