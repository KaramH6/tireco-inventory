using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TireCo.Api.Auth;
using TireCo.Core.Dtos;
using TireCo.Core.Enums;
using TireCo.Core.Interfaces;

namespace TireCo.Api.Controllers;

[ApiController, Authorize]
public class ReportsController(IReportService reports) : ControllerBase
{
    [HttpGet("api/dashboard")]
    public Task<DashboardDto> Dashboard(CancellationToken ct) => reports.GetDashboardAsync(ct);

    [HttpGet("api/reports/current-stock"), Authorize(Roles = Roles.AdminOrManager)]
    public Task<IReadOnlyList<CurrentStockRow>> CurrentStock([FromQuery] ReportFilter filter, CancellationToken ct) => reports.CurrentStockAsync(filter, ct);

    [HttpGet("api/reports/low-stock"), Authorize(Roles = Roles.AdminOrManager)]
    public Task<IReadOnlyList<LowStockRow>> LowStock(CancellationToken ct) => reports.LowStockAsync(ct);

    [HttpGet("api/reports/movement-history"), Authorize(Roles = Roles.AdminOrManager)]
    public Task<IReadOnlyList<MovementHistoryRow>> MovementHistory([FromQuery] ReportFilter filter, CancellationToken ct) => reports.MovementHistoryAsync(filter, ct);

    [HttpGet("api/reports/parts-used"), Authorize(Roles = Roles.AdminOrManager)]
    public Task<IReadOnlyList<PartsUsedRow>> PartsUsed([FromQuery] ReportFilter filter, CancellationToken ct) => reports.PartsUsedAsync(filter, ct);

    // Admin can view reports but not export them.
    [HttpGet("api/reports/{type}/export"), Authorize(Roles = Roles.Manager)]
    public async Task<IActionResult> Export(ReportType type, [FromQuery] ReportFilter filter, CancellationToken ct) =>
        File(await reports.ExportCsvAsync(type, filter, ct), "text/csv", $"{type}.csv");
}
