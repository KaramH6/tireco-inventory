using TireCo.Core.Dtos;
using TireCo.Core.Entities;
using TireCo.Core.Enums;

namespace TireCo.Core.Interfaces;

public interface IUserService
{
    Task<IReadOnlyList<UserDto>> ListAsync(string? search, CancellationToken ct);
    Task<UserDto> GetAsync(int id, CancellationToken ct);
    Task<UserDto> CreateAsync(CreateUserRequest request, CancellationToken ct);
    Task<UserDto> UpdateAsync(int id, UpdateUserRequest request, int actingUserId, CancellationToken ct);
    Task<UserDto> SetActiveAsync(int id, bool active, int actingUserId, CancellationToken ct);
    Task ResetPasswordAsync(int id, ResetPasswordRequest request, CancellationToken ct);
    Task<UserDto> UnlockAsync(int id, CancellationToken ct);
    Task<IReadOnlyList<RoleDto>> ListRolesAsync(CancellationToken ct);
}

public interface ISettingsService
{
    Task<SettingsDto> GetAsync(CancellationToken ct);
    Task<SettingsDto> UpdateAsync(int userId, SettingsDto settings, CancellationToken ct);
    Task<IReadOnlyList<UnitDto>> ListUnitsAsync(CancellationToken ct);
    Task<UnitDto> CreateUnitAsync(UnitRequest request, CancellationToken ct);
    Task<UnitDto> UpdateUnitAsync(int id, UnitRequest request, CancellationToken ct);
    Task DeleteUnitAsync(int id, CancellationToken ct);
}

public interface ICatalogueService
{
    Task<IReadOnlyList<CategoryDto>> ListCategoriesAsync(CancellationToken ct);
    Task<CategoryDto> CreateCategoryAsync(CategoryRequest request, CancellationToken ct);
    Task<CategoryDto> UpdateCategoryAsync(int id, CategoryRequest request, CancellationToken ct);
    Task DeleteCategoryAsync(int id, CancellationToken ct);
    Task<PagedResult<ProductListItem>> ListProductsAsync(ProductQuery query, CancellationToken ct);
    Task<IReadOnlyList<ProductListItem>> ListLowStockAsync(CancellationToken ct);
    Task<ProductDetail> GetProductAsync(int id, CancellationToken ct);
    Task<ProductDetail> CreateProductAsync(int userId, CreateProductRequest request, CancellationToken ct);
    Task<ProductDetail> UpdateProductAsync(int id, UpdateProductRequest request, CancellationToken ct);
    Task DeleteProductAsync(int id, CancellationToken ct);
    Task<ProductDetail> SetProductActiveAsync(int id, bool active, CancellationToken ct);
}

public interface IStockMovementService
{
    Task<MovementResult> StockInAsync(int userId, StockInRequest request, CancellationToken ct);
    Task<MovementResult> StockOutAsync(int userId, StockOutRequest request, CancellationToken ct);
    Task<MovementResult> AdjustAsync(int userId, AdjustmentRequest request, CancellationToken ct);
    Task<PagedResult<MovementDto>> ListAsync(MovementQuery query, CancellationToken ct);

    // The only place quantity changes. Stages the movement and updates the product in memory;
    // the caller saves once, so movement and product are stored together.
    void Apply(Product product, StockMovement movement);
}

public interface IVehicleJobService
{
    Task<IReadOnlyList<JobListItem>> ListAsync(JobQuery query, CancellationToken ct);
    Task<JobDetail> GetAsync(int id, CancellationToken ct);
    Task<JobDetail> OpenAsync(int userId, OpenJobRequest request, CancellationToken ct);
    Task<JobDetail> IssuePartAsync(int userId, int id, IssuePartRequest request, CancellationToken ct);
    Task<JobDetail> CloseAsync(int id, CancellationToken ct);
}

public interface IReportService
{
    Task<DashboardDto> GetDashboardAsync(CancellationToken ct);
    Task<IReadOnlyList<CurrentStockRow>> CurrentStockAsync(ReportFilter filter, CancellationToken ct);
    Task<IReadOnlyList<LowStockRow>> LowStockAsync(CancellationToken ct);
    Task<IReadOnlyList<MovementHistoryRow>> MovementHistoryAsync(ReportFilter filter, CancellationToken ct);
    Task<IReadOnlyList<PartsUsedRow>> PartsUsedAsync(ReportFilter filter, CancellationToken ct);
    Task<byte[]> ExportCsvAsync(ReportType type, ReportFilter filter, CancellationToken ct);
}
