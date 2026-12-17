using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TireCo.Api.Auth;
using TireCo.Core.Dtos;
using TireCo.Core.Interfaces;

namespace TireCo.Api.Controllers;

[ApiController, Route("api/categories"), Authorize(Roles = Roles.ManagerOrStorekeeper)]
public class CategoriesController(ICatalogueService catalogue) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<CategoryDto>> List(CancellationToken ct) => catalogue.ListCategoriesAsync(ct);

    [HttpPost, Authorize(Roles = Roles.Manager)]
    public Task<CategoryDto> Create(CategoryRequest request, CancellationToken ct) => catalogue.CreateCategoryAsync(request, ct);

    [HttpPut("{id:int}"), Authorize(Roles = Roles.Manager)]
    public Task<CategoryDto> Update(int id, CategoryRequest request, CancellationToken ct) => catalogue.UpdateCategoryAsync(id, request, ct);

    [HttpDelete("{id:int}"), Authorize(Roles = Roles.Manager)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await catalogue.DeleteCategoryAsync(id, ct);
        return NoContent();
    }
}
