using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using TireCo.Core.Dtos;
using TireCo.Core.Enums;
using TireCo.Core.Interfaces;

namespace TireCo.Core.Services;

public class ReportService(IDataAccess db) : IReportService
{
    private const int DashboardLowStockItems = 5;

    public async Task<DashboardDto> GetDashboardAsync(CancellationToken ct)
    {
        var active = db.Products.AsNoTracking().Where(p => p.IsActive);
        var lowItems = await active.NeedingStock().Include(p => p.Category).Include(p => p.Unit)
            .OrderBy(p => p.QuantityOnHand).ThenBy(p => p.Name).Take(DashboardLowStockItems).ToListAsync(ct);
        return new(await active.CountAsync(ct), await active.WithStatus(StockStatus.LowStock).CountAsync(ct),
            await active.WithStatus(StockStatus.OutOfStock).CountAsync(ct),
            await db.VehicleJobs.CountAsync(j => j.Status == JobStatus.Open, ct),
            lowItems.Select(Queries.ToListItem).ToList());
    }

    public async Task<IReadOnlyList<CurrentStockRow>> CurrentStockAsync(ReportFilter f, CancellationToken ct)
    {
        var products = db.Products.AsNoTracking().Where(p => p.IsActive);
        if (f.CategoryId is { } categoryId) products = products.Where(p => p.CategoryId == categoryId);
        var rows = await products.Include(p => p.Category).Include(p => p.Unit).OrderBy(p => p.Name).ToListAsync(ct);
        return rows.Select(p => new CurrentStockRow(p.Code, p.Name, p.Category.Name, p.Unit.Name, p.QuantityOnHand,
            p.MinimumStockLevel, p.GetStockStatus(), p.UnitPrice, p.QuantityOnHand * p.UnitPrice)).ToList();
    }

    public async Task<IReadOnlyList<LowStockRow>> LowStockAsync(CancellationToken ct)
    {
        var rows = await db.Products.AsNoTracking().NeedingStock().Include(p => p.Category)
            .OrderBy(p => p.QuantityOnHand).ThenBy(p => p.Name).ToListAsync(ct);
        return rows.Select(p => new LowStockRow(p.Code, p.Name, p.Category.Name, p.QuantityOnHand, p.MinimumStockLevel,
            p.GetStockStatus(), p.MinimumStockLevel * 2 - p.QuantityOnHand)).ToList();
    }

    public async Task<IReadOnlyList<MovementHistoryRow>> MovementHistoryAsync(ReportFilter f, CancellationToken ct)
    {
        var movements = db.StockMovements.AsNoTracking().InRange(f.From, f.To);
        if (!string.IsNullOrWhiteSpace(f.Product))
            movements = movements.Where(m => m.Product.Name.Contains(f.Product) || m.Product.Code.Contains(f.Product));
        if (f.Type is { } type) movements = movements.Where(m => m.MovementType == type);
        if (!string.IsNullOrWhiteSpace(f.User)) movements = movements.Where(m => m.User.FullName.Contains(f.User));
        return await movements.OrderByDescending(m => m.MovementDate).ThenByDescending(m => m.MovementId)
            .Select(m => new MovementHistoryRow(m.MovementDate, m.Product.Code, m.Product.Name, m.MovementType, m.Quantity,
                m.UnitPrice, m.User.FullName, m.Job == null ? null : m.Job.JobNumber, m.Reason,
                m.SupplierName, m.DeliveryNoteNo)).ToListAsync(ct);
    }

    // PartCount is the total quantity issued; dates filter on when the part was issued.
    public async Task<IReadOnlyList<PartsUsedRow>> PartsUsedAsync(ReportFilter f, CancellationToken ct)
    {
        var parts = db.StockMovements.AsNoTracking().Where(m => m.JobId != null).InRange(f.From, f.To);
        if (!string.IsNullOrWhiteSpace(f.Plate)) parts = parts.Where(m => m.Job!.PlateNumber.Contains(f.Plate));
        return await parts.GroupBy(m => new { m.Job!.JobNumber, m.Job.PlateNumber }).OrderBy(g => g.Key.JobNumber)
            .Select(g => new PartsUsedRow(g.Key.JobNumber, g.Key.PlateNumber, -g.Sum(m => m.Quantity),
                g.Sum(m => -m.Quantity * m.UnitPrice))).ToListAsync(ct);
    }

    public async Task<byte[]> ExportCsvAsync(ReportType type, ReportFilter f, CancellationToken ct) => type switch
    {
        ReportType.CurrentStock => ToCsv(await CurrentStockAsync(f, ct)),
        ReportType.LowStock => ToCsv(await LowStockAsync(ct)),
        ReportType.MovementHistory => ToCsv(await MovementHistoryAsync(f, ct)),
        _ => ToCsv(await PartsUsedAsync(f, ct)),
    };

    // One generic writer: the header row is the row record's property names, in order.
    private static byte[] ToCsv<T>(IEnumerable<T> rows)
    {
        var props = typeof(T).GetProperties();
        var lines = new[] { string.Join(',', props.Select(p => p.Name)) }
            .Concat(rows.Select(r => string.Join(',', props.Select(p => Cell(p.GetValue(r))))));
        return new UTF8Encoding(true).GetPreamble().Concat(Encoding.UTF8.GetBytes(string.Join("\r\n", lines) + "\r\n")).ToArray();
    }

    private static string Cell(object? value)
    {
        var text = value switch
        {
            null => "",
            DateTime d => d.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
            IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
            _ => value.ToString() ?? "",
        };
        // A leading = + - @ would run as a formula in Excel; strings only, so negative numbers stay numbers.
        if (value is string && text.Length > 0 && "=+-@".Contains(text[0])) text = "'" + text;
        return text.IndexOfAny([',', '"', '\r', '\n']) >= 0 ? $"\"{text.Replace("\"", "\"\"")}\"" : text;
    }
}
