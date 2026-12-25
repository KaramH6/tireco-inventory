using TireCo.Core.Enums;

namespace TireCo.Core.Dtos;

// One filter record for every report and its export; each report reads only the fields it needs.
// Product (name or code) and User (name) are typed text, because no role may list both products and users.
public record ReportFilter(DateTime? From, DateTime? To, int? CategoryId, string? Product, MovementType? Type, string? User, string? Plate);

public record CurrentStockRow(string Code, string Name, string Category, string Unit, int QuantityOnHand,
    int MinimumStockLevel, StockStatus Status, decimal UnitPrice, decimal StockValue);

// SuggestedReorder = MinimumStockLevel * 2 - QuantityOnHand.
public record LowStockRow(string Code, string Name, string Category, int QuantityOnHand, int MinimumStockLevel,
    StockStatus Status, int SuggestedReorder);

public record MovementHistoryRow(DateTime MovementDate, string ProductCode, string ProductName, MovementType MovementType,
    int Quantity, decimal UnitPrice, string UserName, string? JobNumber, string? Reason,
    string? SupplierName, string? DeliveryNoteNo);

public record PartsUsedRow(string JobNumber, string PlateNumber, int PartCount, decimal TotalCost);
