using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TireCo.Api.Auth;
using TireCo.Core.Dtos;
using TireCo.Core.Interfaces;

namespace TireCo.Api.Controllers;

// Class roles allow reading; a method-level role narrows a write to the Manager.
[ApiController, Route("api/products"), Authorize(Roles = Roles.ManagerOrStorekeeper)]
public class ProductsController(ICatalogueService catalogue) : ControllerBase
{
    [HttpGet]
    public Task<PagedResult<ProductListItem>> List([FromQuery] ProductQuery query, CancellationToken ct) => catalogue.ListProductsAsync(query, ct);

    [HttpGet("low-stock")]
    public Task<IReadOnlyList<ProductListItem>> LowStock(CancellationToken ct) => catalogue.ListLowStockAsync(ct);

    [HttpGet("{id:int}")]
    public Task<ProductDetail> Get(int id, CancellationToken ct) => catalogue.GetProductAsync(id, ct);

    [HttpPost, Authorize(Roles = Roles.Manager)]
    public Task<ProductDetail> Create(CreateProductRequest request, CancellationToken ct) => catalogue.CreateProductAsync(User.GetUserId(), request, ct);

    [HttpPut("{id:int}"), Authorize(Roles = Roles.Manager)]
    public Task<ProductDetail> Update(int id, UpdateProductRequest request, CancellationToken ct) => catalogue.UpdateProductAsync(id, request, ct);

    [HttpDelete("{id:int}"), Authorize(Roles = Roles.Manager)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await catalogue.DeleteProductAsync(id, ct);
        return NoContent();
    }

    [HttpPost("{id:int}/deactivate"), Authorize(Roles = Roles.Manager)]
    public Task<ProductDetail> Deactivate(int id, CancellationToken ct) => catalogue.SetProductActiveAsync(id, false, ct);

    [HttpPost("{id:int}/activate"), Authorize(Roles = Roles.Manager)]
    public Task<ProductDetail> Activate(int id, CancellationToken ct) => catalogue.SetProductActiveAsync(id, true, ct);
}
