using Microsoft.EntityFrameworkCore;
using YazSat.Domain.Entities.Support;
using YazSat.Domain.Interfaces.Repositories;
using YazSat.Infrastructure.Persistence;

namespace YazSat.Infrastructure.Persistence.Repositories;

public class ReviewRepository(YazSatDbContext db) : IReviewRepository
{
    public async Task<Review?> GetByIdAsync(Guid id, CancellationToken ct = default) => await db.Reviews.FindAsync([id], ct);
    public async Task<Review?> GetByOrderIdAsync(Guid orderId, CancellationToken ct = default) =>
        await db.Reviews.FirstOrDefaultAsync(r => r.OrderId == orderId, ct);
    public async Task<(IEnumerable<Review> Items, int Total)> GetByProductAsync(int page, int size, Guid productId, CancellationToken ct = default)
    {
        var q = db.Reviews.Include(r => r.Reviewer).Where(r => r.ProductId == productId);
        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(r => r.CreatedAt).Skip((page - 1) * size).Take(size).ToListAsync(ct);
        return (items, total);
    }
    public async Task AddAsync(Review entity, CancellationToken ct = default) => await db.Reviews.AddAsync(entity, ct);
    public void Update(Review entity) => db.Reviews.Update(entity);
    public void Remove(Review entity) => db.Reviews.Remove(entity);
}
