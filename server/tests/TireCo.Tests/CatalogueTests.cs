using System.Net;
using TireCo.Core.Dtos;
using TireCo.Core.Entities;
using TireCo.Core.Enums;

namespace TireCo.Tests;

public class CatalogueTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Storekeeper_reads_but_cannot_write_products_or_categories()
    {
        var manager = await factory.ClientAsync(ApiFactory.Manager);
        var product = await manager.NewProduct();
        var storekeeper = await factory.ClientAsync(ApiFactory.Storekeeper);

        Assert.Equal(HttpStatusCode.OK, (await storekeeper.GetAsync($"/api/products/{product.ProductId}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await storekeeper.GetAsync("/api/categories")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await storekeeper.PostJson("/api/categories", new CategoryRequest("x"))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await storekeeper.DeleteAsync($"/api/products/{product.ProductId}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await (await factory.ClientAsync(ApiFactory.Admin)).GetAsync("/api/products")).StatusCode);
    }

    [Fact]
    public async Task Duplicate_code_is_refused_with_the_field_named()
    {
        var manager = await factory.ClientAsync(ApiFactory.Manager);
        var product = await manager.NewProduct();
        var duplicate = await manager.PostJson("/api/products", new CreateProductRequest(product.Code, "Again", product.CategoryId, 1, 1m, 0, null, null));
        Assert.Equal(HttpStatusCode.BadRequest, duplicate.StatusCode);
        Assert.Contains("code", await duplicate.ErrorFields());
    }

    [Fact]
    public async Task Opening_quantity_creates_an_opening_stock_movement_and_minimum_defaults_to_the_setting()
    {
        var product = await (await factory.ClientAsync(ApiFactory.Manager)).NewProduct(quantity: 12, minimum: null);

        Assert.Equal(12, product.QuantityOnHand);
        Assert.Equal(5, product.MinimumStockLevel);   // seeded DefaultMinimumStockLevel
        var movement = Assert.Single(product.RecentMovements);
        Assert.Equal((MovementType.StockIn, 12, "Opening stock"), (movement.MovementType, movement.Quantity, movement.Reason));
    }

    [Fact]
    public async Task Update_cannot_change_quantity()
    {
        var manager = await factory.ClientAsync(ApiFactory.Manager);
        var product = await manager.NewProduct(quantity: 10);
        var updated = await manager.PutJson($"/api/products/{product.ProductId}", new UpdateProductRequest(
            product.Code, "Renamed", product.CategoryId, product.UnitId, 99m, 2, null)).Read<ProductDetail>();
        Assert.Equal((10, "Renamed", 99m), (updated.QuantityOnHand, updated.Name, updated.UnitPrice));
    }

    [Fact]
    public async Task Delete_is_refused_with_movements_or_products_and_allowed_when_unused()
    {
        var manager = await factory.ClientAsync(ApiFactory.Manager);
        var withStock = await manager.NewProduct(quantity: 3);
        Assert.Equal(HttpStatusCode.Conflict, (await manager.DeleteAsync($"/api/products/{withStock.ProductId}")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await manager.DeleteAsync($"/api/categories/{withStock.CategoryId}")).StatusCode);

        var empty = await manager.NewProduct(quantity: 0);   // no opening movement
        Assert.Equal(HttpStatusCode.NoContent, (await manager.DeleteAsync($"/api/products/{empty.ProductId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await manager.DeleteAsync($"/api/categories/{empty.CategoryId}")).StatusCode);
    }

    // The SQL filter and Product.GetStockStatus() must agree on every boundary.
    [Theory]
    [InlineData(0, 5, StockStatus.OutOfStock)]
    [InlineData(0, 0, StockStatus.OutOfStock)]
    [InlineData(4, 5, StockStatus.LowStock)]
    [InlineData(5, 5, StockStatus.InStock)]
    [InlineData(1, 0, StockStatus.InStock)]
    public async Task Status_filter_matches_GetStockStatus(int quantity, int minimum, StockStatus expected)
    {
        var manager = await factory.ClientAsync(ApiFactory.Manager);
        var product = await manager.NewProduct(quantity, minimum: minimum);
        Assert.Equal(expected, new Product { QuantityOnHand = quantity, MinimumStockLevel = minimum }.GetStockStatus());

        foreach (var status in Enum.GetValues<StockStatus>())
        {
            var page = await manager.GetJson<PagedResult<ProductListItem>>($"/api/products?categoryId={product.CategoryId}&status={status}");
            Assert.Equal(status == expected, page.Items.Any(i => i.ProductId == product.ProductId));
        }
    }

    [Fact]
    public async Task Search_matches_name_or_code_and_pages()
    {
        var manager = await factory.ClientAsync(ApiFactory.Manager);
        var product = await manager.NewProduct();
        foreach (var term in new[] { product.Code, product.Name[5..] })
        {
            var page = await manager.GetJson<PagedResult<ProductListItem>>($"/api/products?search={term}&pageSize=1");
            Assert.Equal(1, page.TotalCount);
            Assert.Equal(product.ProductId, Assert.Single(page.Items).ProductId);
        }
    }

    [Fact]
    public async Task Inactive_product_is_listed_but_not_under_a_stock_status_or_for_picking()
    {
        var manager = await factory.ClientAsync(ApiFactory.Manager);
        var product = await manager.NewProduct(quantity: 1, minimum: 5);
        await manager.PostAsync($"/api/products/{product.ProductId}/deactivate", null).Read<ProductDetail>();

        async Task<int> Count(string filter) =>
            (await manager.GetJson<PagedResult<ProductListItem>>($"/api/products?search={product.Code}{filter}")).TotalCount;
        Assert.Equal((1, 0, 0), (await Count(""), await Count("&status=LowStock"), await Count("&isActive=true")));
        Assert.Equal(HttpStatusCode.BadRequest, (await manager.StockOut(product.ProductId, 1)).StatusCode);   // and it cannot move
    }
}
