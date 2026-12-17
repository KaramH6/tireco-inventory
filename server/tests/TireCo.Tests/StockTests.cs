using System.Net;
using TireCo.Core.Dtos;
using TireCo.Core.Enums;

namespace TireCo.Tests;

public class StockTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private Task<HttpClient> Manager() => factory.ClientAsync(ApiFactory.Manager);

    [Fact]
    public async Task Stock_out_above_on_hand_is_refused_and_nothing_is_saved()
    {
        var manager = await Manager();
        var product = await manager.NewProduct(quantity: 3);

        Assert.Equal(HttpStatusCode.BadRequest, (await manager.StockOut(product.ProductId, 4)).StatusCode);

        var after = await manager.GetJson<ProductDetail>($"/api/products/{product.ProductId}");
        Assert.Equal(3, after.QuantityOnHand);
        Assert.Single(after.RecentMovements);   // only the opening stock
    }

    [Fact]
    public async Task Two_parallel_stock_outs_of_the_last_unit_let_exactly_one_succeed()
    {
        var manager = await Manager();
        var product = await manager.NewProduct(quantity: 1);
        var storekeeper = await factory.ClientAsync(ApiFactory.Storekeeper);

        var results = await Task.WhenAll(manager.StockOut(product.ProductId, 1), storekeeper.StockOut(product.ProductId, 1));

        Assert.Single(results, r => r.IsSuccessStatusCode);
        // The loser is a 409 (saved at the same moment) or a 400 (read after the winner committed).
        Assert.Contains(results.Single(r => !r.IsSuccessStatusCode).StatusCode, new[] { HttpStatusCode.Conflict, HttpStatusCode.BadRequest });
        Assert.Equal(0, (await manager.GetJson<ProductDetail>($"/api/products/{product.ProductId}")).QuantityOnHand);
    }

    [Fact]
    public async Task Movements_sum_to_quantity_on_hand_after_a_mixed_sequence()
    {
        var manager = await Manager();
        var storekeeper = await factory.ClientAsync(ApiFactory.Storekeeper);
        var product = await manager.NewProduct(quantity: 10);

        await storekeeper.PostJson("/api/stock-movements/stock-in", new StockInRequest(product.ProductId, 5, null, "Supplier", "DN-1")).Read<MovementResult>();
        await storekeeper.StockOut(product.ProductId, 4);
        var adjusted = await manager.PostJson("/api/stock-movements/adjustment", new AdjustmentRequest(product.ProductId, 8, "Count")).Read<MovementResult>();

        Assert.Equal((-3, 8), (adjusted.Movement.Quantity, adjusted.NewQuantityOnHand));   // stores counted − on hand (11)
        var list = await manager.GetJson<PagedResult<MovementDto>>($"/api/stock-movements?productId={product.ProductId}");
        Assert.Equal(8, list.Items.Sum(m => m.Quantity));
    }

    [Fact]
    public async Task Adjustment_to_the_same_quantity_is_refused_and_only_the_manager_may_adjust()
    {
        var manager = await Manager();
        var product = await manager.NewProduct(quantity: 6);

        var same = await manager.PostJson("/api/stock-movements/adjustment", new AdjustmentRequest(product.ProductId, 6, "Count"));
        Assert.Equal(HttpStatusCode.BadRequest, same.StatusCode);
        Assert.Contains("countedquantity", await same.ErrorFields());

        var storekeeper = await factory.ClientAsync(ApiFactory.Storekeeper);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await storekeeper.PostJson("/api/stock-movements/adjustment", new AdjustmentRequest(product.ProductId, 5, "Count"))).StatusCode);
    }

    [Fact]
    public async Task Movement_records_the_signed_in_user_and_the_current_price()
    {
        var manager = await Manager();
        var product = await manager.NewProduct(price: 10m);
        await manager.PutJson($"/api/products/{product.ProductId}", new UpdateProductRequest(
            product.Code, product.Name, product.CategoryId, product.UnitId, 12.5m, product.MinimumStockLevel, null)).Read<ProductDetail>();

        var storekeeper = await factory.ClientAsync(ApiFactory.Storekeeper);
        var me = await storekeeper.GetJson<CurrentUser>("/api/auth/me");
        var movement = (await storekeeper.PostJson("/api/stock-movements/stock-in", new StockInRequest(product.ProductId, 2, null, null, null)).Read<MovementResult>()).Movement;

        Assert.Equal((me.UserId, 12.5m, MovementType.StockIn), (movement.UserId, movement.UnitPrice, movement.MovementType));
    }

    [Fact]
    public async Task Movements_cannot_be_edited_or_deleted()
    {
        var manager = await Manager();
        foreach (var method in new[] { HttpMethod.Put, HttpMethod.Delete, HttpMethod.Patch })
        {
            var status = (await manager.SendAsync(new HttpRequestMessage(method, "/api/stock-movements/1"))).StatusCode;
            Assert.Contains(status, new[] { HttpStatusCode.NotFound, HttpStatusCode.MethodNotAllowed });
        }
    }

    [Fact]
    public async Task Low_stock_list_and_dashboard_follow_a_movement()
    {
        var manager = await Manager();
        var product = await manager.NewProduct(quantity: 6, minimum: 5);
        var before = await manager.GetJson<DashboardDto>("/api/dashboard");
        Assert.DoesNotContain(await manager.GetJson<ProductListItem[]>("/api/products/low-stock"), p => p.ProductId == product.ProductId);

        await manager.StockOut(product.ProductId, 2);

        Assert.Contains(await manager.GetJson<ProductListItem[]>("/api/products/low-stock"), p => p.ProductId == product.ProductId);
        Assert.Equal(before.LowStockCount + 1, (await manager.GetJson<DashboardDto>("/api/dashboard")).LowStockCount);
    }

    [Fact]
    public async Task Huge_stock_in_is_refused_instead_of_wrapping_the_quantity()
    {
        var manager = await Manager();
        var product = await manager.NewProduct(quantity: 5);
        var response = await manager.PostJson("/api/stock-movements/stock-in",
            new StockInRequest(product.ProductId, int.MaxValue, null, null, null));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(5, (await manager.GetJson<ProductDetail>($"/api/products/{product.ProductId}")).QuantityOnHand);
    }

    [Fact]
    public async Task Absurd_quantity_is_a_field_error_on_quantity()
    {
        var manager = await Manager();
        var product = await manager.NewProduct();
        var response = await manager.PostJson("/api/stock-movements/stock-in", new StockInRequest(product.ProductId, 1_000_001, null, null, null));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("quantity", await response.ErrorFields());
    }
}
