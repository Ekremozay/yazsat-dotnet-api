using Microsoft.EntityFrameworkCore.Storage;
using YazSat.Domain.Interfaces.Repositories;
using YazSat.Infrastructure.Persistence.Repositories;

namespace YazSat.Infrastructure.Persistence;

public class UnitOfWork(YazSatDbContext db) : IUnitOfWork
{
    private IDbContextTransaction? _transaction;

    // ── Repositories ──────────────────────────────────────────────
    public IUserRepository         Users          { get; } = new UserRepository(db);
    public IRoleRepository         Roles          { get; } = new RoleRepository(db);
    public ISessionRepository      Sessions       { get; } = new SessionRepository(db);
    public IProductRepository      Products       { get; } = new ProductRepository(db);
    public ICategoryRepository     Categories     { get; } = new CategoryRepository(db);
    public IOrderRepository        Orders         { get; } = new OrderRepository(db);
    public ITicketRepository       Tickets        { get; } = new TicketRepository(db);
    public IReviewRepository       Reviews        { get; } = new ReviewRepository(db);
    public ISellerProfileRepository SellerProfiles { get; } = new SellerProfileRepository(db);

    public Task<int> SaveChangesAsync(CancellationToken ct = default) =>
        db.SaveChangesAsync(ct);

    public async Task BeginTransactionAsync(CancellationToken ct = default) =>
        _transaction = await db.Database.BeginTransactionAsync(ct);

    public async Task CommitAsync(CancellationToken ct = default)
    {
        if (_transaction is null) return;
        await _transaction.CommitAsync(ct);
        await _transaction.DisposeAsync();
        _transaction = null;
    }

    public async Task RollbackAsync(CancellationToken ct = default)
    {
        if (_transaction is null) return;
        await _transaction.RollbackAsync(ct);
        await _transaction.DisposeAsync();
        _transaction = null;
    }

    public void Dispose()
    {
        _transaction?.Dispose();
        db.Dispose();
        GC.SuppressFinalize(this);
    }
}
