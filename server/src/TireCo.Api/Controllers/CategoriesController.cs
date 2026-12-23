using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TireCo.Api.Auth;
using TireCo.Core.Dtos;
using TireCo.Core.Interfaces;

namespace TireCo.Api.Controllers;

// Readable by anyone signed in (the Administrator filters reports by category), writable by the Manager.
[ApiController, Route("api/categories"), Authorize]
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
