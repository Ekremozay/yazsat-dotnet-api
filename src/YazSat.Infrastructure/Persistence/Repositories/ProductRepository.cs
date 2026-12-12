using Microsoft.EntityFrameworkCore;
using YazSat.Domain.Entities.Catalog;
using YazSat.Domain.Enums;
using YazSat.Domain.Interfaces.Repositories;
using YazSat.Infrastructure.Persistence;
using YazSat.Infrastructure.Persistence.Configurations;

namespace YazSat.Infrastructure.Persistence.Repositories;

public class ProductRepository(YazSatDbContext db) : IProductRepository
{
    public async Task<Product?> GetByIdAsync(Guid id, CancellationToken ct = default) => await db.Products.FindAsync([id], ct);

    public async Task<Product?> GetBySlugAsync(string slug, CancellationToken ct = default) =>
        await db.Products.Include(p => p.Developer).Include(p => p.Category).FirstOrDefaultAsync(p => p.Slug == slug, ct);

    public async Task<Product?> GetWithDetailsAsync(Guid id, CancellationToken ct = default) =>
        await db.Products
            .Include(p => p.Developer)
            .Include(p => p.Category)
            .Include(p => p.SupportPlans)
            .Include(p => p.Media)
            .FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<bool> SlugExistsAsync(string slug, Guid? excludeId = null, CancellationToken ct = default) =>
        await db.Products.AnyAsync(p => p.Slug == slug && (excludeId == null || p.Id != excludeId), ct);

    public async Task<(IEnumerable<Product> Items, int Total)> GetPagedAsync(
        int page, int size, string? search, ProductStatus? status,
        Guid? developerId, Guid? categoryId, string? sortBy, CancellationToken ct = default)
    {
        var q = db.Products.Include(p => p.Developer).Include(p => p.Category).AsQueryable();
        if (!string.IsNullOrEmpty(search))
            q = q.Where(p => EF.Functions.ILike(p.Title, $"%{search}%") || EF.Functions.ILike(p.ShortDesc, $"%{search}%"));
        if (status.HasValue) q = q.Where(p => p.Status == status);
        if (developerId.HasValue) q = q.Where(p => p.DeveloperId == developerId);
        if (categoryId.HasValue) q = q.Where(p => p.CategoryId == categoryId);
        q = sortBy switch
        {
            "price_asc"   => q.OrderBy(p => p.Price),
            "price_desc"  => q.OrderByDescending(p => p.Price),
            "rating"      => q.OrderByDescending(p => p.AvgRating),
            "popular"     => q.OrderByDescending(p => p.ViewCount),
            _             => q.OrderByDescending(p => p.CreatedAt)
        };
        var total = await q.CountAsync(ct);
        var items = await q.Skip((page - 1) * size).Take(size).ToListAsync(ct);
        return (items, total);
    }

    public async Task<IEnumerable<Category>> GetCategoriesAsync(CancellationToken ct = default) =>
        await db.Categories.Where(c => c.IsActive).OrderBy(c => c.SortOrder).ToListAsync(ct);

    public async Task AddAsync(Product entity, CancellationToken ct = default) => await db.Products.AddAsync(entity, ct);
    public void Update(Product entity) => db.Products.Update(entity);
    public void Remove(Product entity) => db.Products.Remove(entity);
}
