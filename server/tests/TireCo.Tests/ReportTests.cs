using System.Net;
using TireCo.Core.Dtos;
using TireCo.Core.Enums;

namespace TireCo.Tests;

public class ReportTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Admin_can_view_but_not_export_and_storekeeper_can_do_neither()
    {
        var admin = await factory.ClientAsync(ApiFactory.Admin);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/reports/current-stock")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await admin.GetAsync("/api/reports/CurrentStock/export")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/categories")).StatusCode);   // fills the report's category filter

        var storekeeper = await factory.ClientAsync(ApiFactory.Storekeeper);
        Assert.Equal(HttpStatusCode.Forbidden, (await storekeeper.GetAsync("/api/reports/low-stock")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await storekeeper.GetAsync("/api/dashboard")).StatusCode);
    }

    [Fact]
    public async Task Low_stock_report_suggests_two_times_minimum_minus_on_hand()
    {
        var manager = await factory.ClientAsync(ApiFactory.Manager);
        var product = await manager.NewProduct(quantity: 2, minimum: 5);

        var row = (await manager.GetJson<LowStockRow[]>("/api/reports/low-stock")).Single(r => r.Code == product.Code);
        Assert.Equal((StockStatus.LowStock, 8), (row.Status, row.SuggestedReorder));   // 5 × 2 − 2
    }

    [Fact]
    public async Task Movement_history_filters_by_product_type_user_and_dates()
    {
        var manager = await factory.ClientAsync(ApiFactory.Manager);
        var product = await manager.NewProduct(quantity: 10);
        await manager.StockOut(product.ProductId, 1);
        var today = DateTime.Now.ToString("yyyy-MM-dd");

        var all = await manager.GetJson<MovementHistoryRow[]>($"/api/reports/movement-history?product={product.Code}&user=Test&from={today}&to={today}");
        var outs = await manager.GetJson<MovementHistoryRow[]>($"/api/reports/movement-history?product={product.Name}&type=StockOut");
        var past = await manager.GetJson<MovementHistoryRow[]>($"/api/reports/movement-history?product={product.Code}&to=2000-01-01");
        var otherUser = await manager.GetJson<MovementHistoryRow[]>($"/api/reports/movement-history?product={product.Code}&user=Nobody");

        Assert.Equal(2, all.Length);
        Assert.Equal(MovementType.StockOut, Assert.Single(outs).MovementType);
        Assert.Empty(past);
        Assert.Empty(otherUser);
    }

    [Fact]
    public async Task Parts_used_totals_per_job_and_filters_by_plate()
    {
        var manager = await factory.ClientAsync(ApiFactory.Manager);
        var product = await manager.NewProduct(quantity: 10, price: 4m);
        var plate = "PU-" + Guid.NewGuid().ToString("N")[..6];
        var job = await manager.PostJson("/api/jobs", new OpenJobRequest(plate, "Kia", "Rio")).Read<JobDetail>();
        await manager.StockOut(product.ProductId, 3, job.JobId);

        var row = Assert.Single(await manager.GetJson<PartsUsedRow[]>($"/api/reports/parts-used?plate={plate}"));
        Assert.Equal((job.JobNumber, 3, 12m), (row.JobNumber, row.PartCount, row.TotalCost));
    }

    [Fact]
    public async Task Manager_exports_utf8_csv_with_a_header_row()
    {
        var manager = await factory.ClientAsync(ApiFactory.Manager);
        var product = await manager.NewProduct(quantity: 1, minimum: 5);

        var response = await manager.GetAsync("/api/reports/LowStock/export");

        Assert.Equal("text/csv", response.Content.Headers.ContentType!.MediaType);
        var lines = (await response.Content.ReadAsStringAsync()).TrimStart('\uFEFF').Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal("Code,Name,Category,QuantityOnHand,MinimumStockLevel,Status,SuggestedReorder", lines[0]);
        Assert.Contains(lines, l => l.StartsWith(product.Code + ","));
    }

    [Fact]
    public async Task Movement_dates_are_sent_as_utc_and_the_history_names_the_supplier()
    {
        var manager = await factory.ClientAsync(ApiFactory.Manager);
        var product = await manager.NewProduct(quantity: 0);
        await manager.PostJson("/api/stock-movements/stock-in", new StockInRequest(product.ProductId, 4, null, "Amman Parts", "DN-77")).Read<MovementResult>();

        var row = Assert.Single(await manager.GetJson<MovementHistoryRow[]>($"/api/reports/movement-history?product={product.Code}"));
        Assert.Equal(DateTimeKind.Utc, row.MovementDate.Kind);
        Assert.Equal(("Amman Parts", "DN-77"), (row.SupplierName, row.DeliveryNoteNo));
    }
}
