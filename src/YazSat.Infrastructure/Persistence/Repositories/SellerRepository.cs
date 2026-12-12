using Microsoft.EntityFrameworkCore;
using YazSat.Domain.Entities.Partner;
using YazSat.Domain.Interfaces.Repositories;
using YazSat.Infrastructure.Persistence;

namespace YazSat.Infrastructure.Persistence.Repositories;

public class SellerRepository(YazSatDbContext db) : ISellerRepository
{
    public async Task<SellerProfile?> GetByIdAsync(Guid id, CancellationToken ct = default) => await db.SellerProfiles.FindAsync([id], ct);
    public async Task<SellerProfile?> GetByUserIdAsync(Guid userId, CancellationToken ct = default) =>
        await db.SellerProfiles.Include(s => s.User).FirstOrDefaultAsync(s => s.UserId == userId, ct);
    public async Task<SellerProfile?> GetWithPortfolioAsync(Guid sellerId, CancellationToken ct = default) =>
        await db.SellerProfiles.Include(s => s.PortfolioItems).ThenInclude(pi => pi.Product).FirstOrDefaultAsync(s => s.Id == sellerId, ct);
    public async Task AddAsync(SellerProfile entity, CancellationToken ct = default) => await db.SellerProfiles.AddAsync(entity, ct);
    public void Update(SellerProfile entity) => db.SellerProfiles.Update(entity);
    public void Remove(SellerProfile entity) => db.SellerProfiles.Remove(entity);
}
