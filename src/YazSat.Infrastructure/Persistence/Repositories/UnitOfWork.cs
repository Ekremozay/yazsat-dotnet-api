using Microsoft.EntityFrameworkCore.Storage;
using YazSat.Domain.Interfaces.Repositories;
using YazSat.Infrastructure.Persistence;

namespace YazSat.Infrastructure.Persistence.Repositories;

public class UnitOfWork(YazSatDbContext db) : IUnitOfWork
{
    private IDbContextTransaction? _transaction;

    public IUserRepository    Users    { get; } = new UserRepository(db);
    public IProductRepository Products { get; } = new ProductRepository(db);
    public IOrderRepository   Orders   { get; } = new OrderRepository(db);
    public ITicketRepository  Tickets  { get; } = new TicketRepository(db);
    public IReviewRepository  Reviews  { get; } = new ReviewRepository(db);
    public ISellerRepository  Sellers  { get; } = new SellerRepository(db);

    public async Task<int> SaveChangesAsync(CancellationToken ct = default) => await db.SaveChangesAsync(ct);
    public async Task BeginTransactionAsync(CancellationToken ct = default) => _transaction = await db.Database.BeginTransactionAsync(ct);
    public async Task CommitAsync(CancellationToken ct = default) { if (_transaction != null) await _transaction.CommitAsync(ct); }
    public async Task RollbackAsync(CancellationToken ct = default) { if (_transaction != null) await _transaction.RollbackAsync(ct); }
    public void Dispose() { _transaction?.Dispose(); db.Dispose(); }
}
