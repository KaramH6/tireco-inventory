using Microsoft.EntityFrameworkCore;
using TireCo.Core.Dtos;
using TireCo.Core.Entities;
using TireCo.Core.Enums;
using TireCo.Core.Exceptions;
using TireCo.Core.Interfaces;

namespace TireCo.Core.Services;

public class CatalogueService(IDataAccess db, IStockMovementService movements) : ICatalogueService
{
    // ---- Categories ----
    public async Task<IReadOnlyList<CategoryDto>> ListCategoriesAsync(CancellationToken ct) =>
        await db.Categories.AsNoTracking().OrderBy(c => c.Name).Select(c => new CategoryDto(c.CategoryId, c.Name)).ToListAsync(ct);

    public async Task<CategoryDto> CreateCategoryAsync(CategoryRequest request, CancellationToken ct)
    {
        var category = new Category();
        await SaveCategoryAsync(category, request, ct);
        return new(category.CategoryId, category.Name);
    }

    public async Task<CategoryDto> UpdateCategoryAsync(int id, CategoryRequest request, CancellationToken ct)
    {
        var category = await db.Categories.FindAsync([id], ct) ?? throw new NotFoundException("Category not found.");
        await SaveCategoryAsync(category, request, ct);
        return new(category.CategoryId, category.Name);
    }

    public async Task DeleteCategoryAsync(int id, CancellationToken ct)
    {
        var category = await db.Categories.FindAsync([id], ct) ?? throw new NotFoundException("Category not found.");
        if (await db.Products.AnyAsync(p => p.CategoryId == id, ct))
            throw new ConflictException("Products use this category, so it cannot be deleted.");
        db.Categories.Remove(category);
        await db.SaveChangesAsync(ct);
    }

    private async Task SaveCategoryAsync(Category category, CategoryRequest request, CancellationToken ct)
    {
        var name = request.Name.Trim();
        if (await db.Categories.AnyAsync(c => c.CategoryId != category.CategoryId && c.Name == name, ct))
            throw new BusinessRuleException("A category with this name already exists.", nameof(request.Name));
        category.Name = name;
        if (category.CategoryId == 0) db.Categories.Add(category);
        await db.SaveChangesAsync(ct);
    }

    // ---- Products ----
    public async Task<PagedResult<ProductListItem>> ListProductsAsync(ProductQuery q, CancellationToken ct)
    {
        var products = db.Products.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q.Search))
            products = products.Where(p => p.Name.Contains(q.Search) || p.Code.Contains(q.Search));
        if (q.CategoryId is { } categoryId) products = products.Where(p => p.CategoryId == categoryId);
        if (q.IsActive is { } isActive) products = products.Where(p => p.IsActive == isActive);
        // Stock status only describes products in use, the same as the counts on Home.
        if (q.Status is { } status) products = products.Where(p => p.IsActive).WithStatus(status);

        var page = await products.Include(p => p.Category).Include(p => p.Unit).OrderBy(p => p.Name).ThenBy(p => p.ProductId)
            .Skip((q.Page - 1) * q.PageSize).Take(q.PageSize).ToListAsync(ct);
        return new(page.Select(Queries.ToListItem).ToList(), q.Page, q.PageSize, await products.CountAsync(ct));
    }

    public async Task<IReadOnlyList<ProductListItem>> ListLowStockAsync(CancellationToken ct) =>
        (await db.Products.AsNoTracking().NeedingStock().Include(p => p.Category).Include(p => p.Unit)
            .OrderBy(p => p.QuantityOnHand).ThenBy(p => p.Name).ToListAsync(ct)).Select(Queries.ToListItem).ToList();

    public async Task<ProductDetail> GetProductAsync(int id, CancellationToken ct)
    {
        var p = await db.Products.AsNoTracking().Include(x => x.Category).Include(x => x.Unit)
            .SingleOrDefaultAsync(x => x.ProductId == id, ct) ?? throw new NotFoundException("Product not found.");
        var recent = await db.StockMovements.AsNoTracking().Where(m => m.ProductId == id)
            .OrderByDescending(m => m.MovementDate).ThenByDescending(m => m.MovementId).Take(10)
            .Select(Queries.ToMovementDto).ToListAsync(ct);
        return new(p.ProductId, p.Code, p.Name, p.CategoryId, p.Category.Name, p.UnitId, p.Unit.Abbreviation, p.UnitPrice,
            p.QuantityOnHand, p.MinimumStockLevel, p.Description, p.IsActive, p.GetStockStatus(), recent);
    }

    public async Task<ProductDetail> CreateProductAsync(int userId, CreateProductRequest r, CancellationToken ct)
    {
        await EnsureValidAsync(0, r.Code.Trim(), r.CategoryId, r.UnitId, ct);
        var product = new Product
        {
            Code = r.Code.Trim(), Name = r.Name.Trim(), CategoryId = r.CategoryId, UnitId = r.UnitId, UnitPrice = r.UnitPrice,
            MinimumStockLevel = r.MinimumStockLevel ?? await db.GetIntSettingAsync(SettingKeys.DefaultMinimumStockLevel, ct),
            Description = r.Description,
        };
        db.Products.Add(product);
        if (r.OpeningQuantity > 0)
            movements.Apply(product, new()
                { UserId = userId, MovementType = MovementType.StockIn, Quantity = r.OpeningQuantity, Reason = "Opening stock" });
        await db.SaveChangesAsync(ct);
        return await GetProductAsync(product.ProductId, ct);
    }

    public async Task<ProductDetail> UpdateProductAsync(int id, UpdateProductRequest r, CancellationToken ct)
    {
        var product = await FindProductAsync(id, ct);
        await EnsureValidAsync(id, r.Code.Trim(), r.CategoryId, r.UnitId, ct);
        product.Code = r.Code.Trim();
        product.Name = r.Name.Trim();
        product.CategoryId = r.CategoryId;
        product.UnitId = r.UnitId;
        product.UnitPrice = r.UnitPrice;
        product.MinimumStockLevel = r.MinimumStockLevel;
        product.Description = r.Description;
        await db.SaveChangesAsync(ct);
        return await GetProductAsync(id, ct);
    }

    public async Task DeleteProductAsync(int id, CancellationToken ct)
    {
        var product = await FindProductAsync(id, ct);
        if (await db.StockMovements.AnyAsync(m => m.ProductId == id, ct))
            throw new ConflictException("This product has stock movements, so it cannot be deleted. Deactivate it instead.");
        db.Products.Remove(product);
        await db.SaveChangesAsync(ct);
    }

    public async Task<ProductDetail> SetProductActiveAsync(int id, bool active, CancellationToken ct)
    {
        (await FindProductAsync(id, ct)).IsActive = active;
        await db.SaveChangesAsync(ct);
        return await GetProductAsync(id, ct);
    }

    private async Task<Product> FindProductAsync(int id, CancellationToken ct) =>
        await db.Products.FindAsync([id], ct) ?? throw new NotFoundException("Product not found.");

    private async Task EnsureValidAsync(int productId, string code, int categoryId, int unitId, CancellationToken ct)
    {
        if (await db.Products.AnyAsync(p => p.ProductId != productId && p.Code == code, ct))
            throw new BusinessRuleException("Product code is already used.", "Code");
        if (!await db.Categories.AnyAsync(c => c.CategoryId == categoryId, ct))
            throw new BusinessRuleException("Category does not exist.", "CategoryId");
        if (!await db.Units.AnyAsync(u => u.UnitId == unitId, ct))
            throw new BusinessRuleException("Unit does not exist.", "UnitId");
    }
}
