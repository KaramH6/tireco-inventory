namespace TireCo.Core.Dtos;

public record DashboardDto(int TotalProducts, int LowStockCount, int OutOfStockCount, int OpenJobs,
    IReadOnlyList<ProductListItem> LowStockItems);
