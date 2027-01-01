using Microsoft.EntityFrameworkCore;
using Erp.Domain.Entities;
using Erp.Domain.Interfaces;
using Erp.Infra.Data.Context;

namespace Erp.Infra.Data.Repositories;

public sealed class CategoryRepository : ICategoryRepository
{
    private readonly ErpDbContext _context;

    public CategoryRepository(ErpDbContext context)
    {
        _context = context;
    }

    public void Add(Category category) => _context.Categories.Add(category);

    public void Remove(Category category) => _context.Categories.Remove(category);

    public async Task<Category?> FirstOrDefaultAsync(int id, CancellationToken ct = default)
    {
        return await _context.Categories
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id, ct);
    }

    public async Task<Category?> FindForUpdateAsync(int id, CancellationToken ct = default)
    {
        return await _context.Categories
            .FirstOrDefaultAsync(c => c.Id == id, ct);
    }

    public async Task<bool> NameExistsAsync(string name, int? parentCategoryId, int? ignoreCategoryId = null, CancellationToken ct = default)
    {
        var lowered = name.Trim().ToLowerInvariant();

        return await _context.Categories
            .AnyAsync(c => c.Name.ToLower() == lowered
                && c.ParentCategoryId == parentCategoryId
                && (ignoreCategoryId == null || c.Id != ignoreCategoryId), ct);
    }

    public async Task<bool> IsInUseAsync(int id, CancellationToken ct = default)
    {
        return await _context.Categories.AnyAsync(c => c.ParentCategoryId == id, ct)
            || await _context.Products.IgnoreQueryFilters().AnyAsync(p => p.CategoryId == id, ct);
    }

    public async Task<List<Category>> ListAllAsync(CancellationToken ct = default)
    {
        return await _context.Categories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .ThenBy(c => c.Id)
            .ToListAsync(ct);
    }
}
