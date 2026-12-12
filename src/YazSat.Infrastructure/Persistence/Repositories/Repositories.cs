using Microsoft.EntityFrameworkCore;
using YazSat.Domain.Entities.Catalog;
using YazSat.Domain.Entities.Commerce;
using YazSat.Domain.Entities.Core;
using YazSat.Domain.Entities.Partner;
using YazSat.Domain.Entities.Support;
using YazSat.Domain.Interfaces.Repositories;
using YazSat.Infrastructure.Persistence;

namespace YazSat.Infrastructure.Persistence.Repositories;

// ── Generic ───────────────────────────────────────────────────────
public class Repository<T>(YazSatDbContext db) : IRepository<T> where T : class
{
    protected readonly DbSet<T> Set = db.Set<T>();

    public Task<T?> GetByIdAsync(Guid id, CancellationToken ct) =>
        Set.FindAsync([id], ct).AsTask();
    public async Task<IEnumerable<T>> GetAllAsync(CancellationToken ct) =>
        await Set.ToListAsync(ct);
    public async Task AddAsync(T entity, CancellationToken ct) =>
        await Set.AddAsync(entity, ct);
    public void Update(T entity) => Set.Update(entity);
    public void Remove(T entity) => Set.Remove(entity);
}

// ── Users ─────────────────────────────────────────────────────────
public class UserRepository(YazSatDbContext db) : Repository<User>(db), IUserRepository
{
    public Task<User?> GetByEmailAsync(string email, CancellationToken ct) =>
        Set.FirstOrDefaultAsync(u => u.Email == email.ToLowerInvariant(), ct);

    public Task<User?> GetWithRolesAsync(Guid id, CancellationToken ct) =>
        Set.Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
           .FirstOrDefaultAsync(u => u.Id == id, ct);

    public Task<bool> EmailExistsAsync(string email, CancellationToken ct) =>
        Set.AnyAsync(u => u.Email == email.ToLowerInvariant(), ct);

    public async Task<(IEnumerable<User> Items, int Total)> ListAsync(
        string? search, string? role, int page, int size, CancellationToken ct)
    {
        var q = Set.Include(u => u.UserRoles).ThenInclude(ur => ur.Role).AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(u => EF.Functions.ILike(u.Email, $"%{search}%") ||
                              EF.Functions.ILike(u.DisplayName, $"%{search}%"));

        if (!string.IsNullOrWhiteSpace(role))
            q = q.Where(u => u.UserRoles.Any(ur =>
                EF.Functions.ILike(ur.Role.Name, role)));

        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(u => u.CreatedAt)
            .Skip((page - 1) * size).Take(size).ToListAsync(ct);
        return (items, total);
    }
}

public class RoleRepository(YazSatDbContext db) : Repository<Role>(db), IRoleRepository
{
    public Task<Role?> GetByNameAsync(string name, CancellationToken ct) =>
        Set.FirstOrDefaultAsync(r => r.Name == name, ct);

    public async Task<IEnumerable<Role>> GetUserRolesAsync(Guid userId, CancellationToken ct) =>
        await db.UserRoles
            .Include(ur => ur.Role)
            .Where(ur => ur.UserId == userId)
            .Select(ur => ur.Role)
            .ToListAsync(ct);
}

public class SessionRepository(YazSatDbContext db) : Repository<Session>(db), ISessionRepository
{
    public Task<Session?> GetByTokenHashAsync(string hash, CancellationToken ct) =>
        Set.FirstOrDefaultAsync(s => s.TokenHash == hash, ct);

    public Task<Session?> GetByRefreshHashAsync(string hash, CancellationToken ct) =>
        Set.FirstOrDefaultAsync(s => s.RefreshHash == hash, ct);

    public async Task RevokeAllUserSessionsAsync(Guid userId, CancellationToken ct) =>
        await db.Sessions
            .Where(s => s.UserId == userId && s.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.RevokedAt, DateTime.UtcNow), ct);
}

// ── Products ──────────────────────────────────────────────────────
public class ProductRepository(YazSatDbContext db) : Repository<Product>(db), IProductRepository
{
    private IQueryable<Product> WithDetails() =>
        Set.Include(p => p.Developer)
           .Include(p => p.Category)
           .Include(p => p.SupportPlans)
           .Include(p => p.Media);

    public Task<Product?> GetBySlugAsync(string slug, CancellationToken ct) =>
        WithDetails().FirstOrDefaultAsync(p => p.Slug == slug, ct);

    public Task<Product?> GetWithDetailsAsync(Guid id, CancellationToken ct) =>
        WithDetails().FirstOrDefaultAsync(p => p.Id == id, ct);

    public Task<bool> SlugExistsAsync(string slug, Guid? excludeId, CancellationToken ct) =>
        Set.AnyAsync(p => p.Slug == slug && (excludeId == null || p.Id != excludeId), ct);

    public async Task<(IEnumerable<Product> Items, int Total)> ListAsync(
        string? search, string? status, Guid? developerId, Guid? categoryId,
        int page, int size, string sortBy, CancellationToken ct)
    {
        var q = Set.Include(p => p.Developer).Include(p => p.Category).AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(p => EF.Functions.ILike(p.Title, $"%{search}%") ||
                              EF.Functions.ILike(p.Developer.DisplayName, $"%{search}%"));
        if (!string.IsNullOrWhiteSpace(status))
            q = q.Where(p => EF.Functions.ILike(p.Status.ToString(), status));
        if (developerId.HasValue)
            q = q.Where(p => p.DeveloperId == developerId);
        if (categoryId.HasValue)
            q = q.Where(p => p.CategoryId == categoryId);

        var total = await q.CountAsync(ct);
        q = sortBy switch
        {
            "price"       => q.OrderBy(p => p.Price),
            "rating"      => q.OrderByDescending(p => p.AvgRating),
            "views"       => q.OrderByDescending(p => p.ViewCount),
            _             => q.OrderByDescending(p => p.CreatedAt),
        };
        var items = await q.Skip((page - 1) * size).Take(size).ToListAsync(ct);
        return (items, total);
    }

    public async Task<(IEnumerable<Product> Items, int Total)> ListPublishedAsync(
        string? search, Guid? categoryId, decimal? minPrice, decimal? maxPrice,
        int page, int size, string sortBy, CancellationToken ct)
    {
        var q = Set.Include(p => p.Developer).Include(p => p.Category)
            .Where(p => p.Status == Domain.Enums.ProductStatus.Published);

        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(p => EF.Functions.ILike(p.Title, $"%{search}%"));
        if (categoryId.HasValue) q = q.Where(p => p.CategoryId == categoryId);
        if (minPrice.HasValue)   q = q.Where(p => p.Price >= minPrice);
        if (maxPrice.HasValue)   q = q.Where(p => p.Price <= maxPrice);

        var total = await q.CountAsync(ct);
        q = sortBy switch
        {
            "price_asc"  => q.OrderBy(p => p.Price),
            "price_desc" => q.OrderByDescending(p => p.Price),
            "rating"     => q.OrderByDescending(p => p.AvgRating),
            _            => q.OrderByDescending(p => p.PublishedAt),
        };
        var items = await q.Skip((page - 1) * size).Take(size).ToListAsync(ct);
        return (items, total);
    }

    public Task<int> CountPendingReviewAsync(CancellationToken ct) =>
        Set.CountAsync(p => p.Status == Domain.Enums.ProductStatus.PendingReview, ct);
}

public class CategoryRepository(YazSatDbContext db) : Repository<Category>(db), ICategoryRepository
{
    public Task<Category?> GetBySlugAsync(string slug, CancellationToken ct) =>
        Set.FirstOrDefaultAsync(c => c.Slug == slug, ct);

    public async Task<IEnumerable<Category>> GetTreeAsync(CancellationToken ct) =>
        await Set.Include(c => c.Children).OrderBy(c => c.SortOrder).ToListAsync(ct);
}

// ── Orders ────────────────────────────────────────────────────────
public class OrderRepository(YazSatDbContext db) : Repository<Order>(db), IOrderRepository
{
    private IQueryable<Order> WithDetails() =>
        Set.Include(o => o.Customer)
           .Include(o => o.Product)
           .Include(o => o.Seller);

    public Task<Order?> GetByOrderNumberAsync(string num, CancellationToken ct) =>
        Set.FirstOrDefaultAsync(o => o.OrderNumber == num, ct);

    public Task<Order?> GetWithDetailsAsync(Guid id, CancellationToken ct) =>
        WithDetails().FirstOrDefaultAsync(o => o.Id == id, ct);

    public async Task<(IEnumerable<Order> Items, int Total)> ListAsync(
        Guid? customerId, string? status, int page, int size, CancellationToken ct)
    {
        var q = WithDetails().AsQueryable();
        if (customerId.HasValue) q = q.Where(o => o.CustomerId == customerId);
        if (!string.IsNullOrWhiteSpace(status))
            q = q.Where(o => EF.Functions.ILike(o.Status.ToString(), status));

        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(o => o.CreatedAt)
            .Skip((page - 1) * size).Take(size).ToListAsync(ct);
        return (items, total);
    }

    public Task<decimal> GetTotalRevenueAsync(DateTime from, DateTime to, CancellationToken ct) =>
        Set.Where(o => o.PaidAt >= from && o.PaidAt < to)
           .SumAsync(o => o.TotalAmount, ct);

    public Task<int> GetCountByStatusAsync(string status, CancellationToken ct) =>
        Set.CountAsync(o => EF.Functions.ILike(o.Status.ToString(), status), ct);
}

// ── Tickets ───────────────────────────────────────────────────────
public class TicketRepository(YazSatDbContext db) : Repository<Ticket>(db), ITicketRepository
{
    private IQueryable<Ticket> WithDetails() =>
        Set.Include(t => t.Requester)
           .Include(t => t.Assignee)
           .Include(t => t.Product)
           .Include(t => t.Order);

    public Task<Ticket?> GetByTicketNumberAsync(string num, CancellationToken ct) =>
        Set.FirstOrDefaultAsync(t => t.TicketNumber == num, ct);

    public Task<Ticket?> GetWithMessagesAsync(Guid id, CancellationToken ct) =>
        WithDetails()
            .Include(t => t.Messages).ThenInclude(m => m.Sender)
            .FirstOrDefaultAsync(t => t.Id == id, ct);

    public async Task<(IEnumerable<Ticket> Items, int Total)> ListAsync(
        Guid? requesterId, string? status, string? priority,
        bool slaRisk, int page, int size, CancellationToken ct)
    {
        var q = WithDetails().AsQueryable();
        if (requesterId.HasValue) q = q.Where(t => t.RequesterId == requesterId);
        if (!string.IsNullOrWhiteSpace(status))
            q = q.Where(t => EF.Functions.ILike(t.Status.ToString(), status));
        if (!string.IsNullOrWhiteSpace(priority))
            q = q.Where(t => EF.Functions.ILike(t.Priority.ToString(), priority));
        if (slaRisk)
            q = q.Where(t => t.SlaDeadline != null &&
                t.SlaDeadline < DateTime.UtcNow.AddHours(4) &&
                t.Status != Domain.Enums.TicketStatus.Resolved &&
                t.Status != Domain.Enums.TicketStatus.Closed);

        var total = await q.CountAsync(ct);
        // Kritik önce, sonra SLA deadline
        var items = await q
            .OrderBy(t => t.Priority == Domain.Enums.TicketPriority.Critical ? 0 :
                          t.Priority == Domain.Enums.TicketPriority.High ? 1 :
                          t.Priority == Domain.Enums.TicketPriority.Normal ? 2 : 3)
            .ThenBy(t => t.SlaDeadline)
            .ThenByDescending(t => t.CreatedAt)
            .Skip((page - 1) * size).Take(size).ToListAsync(ct);
        return (items, total);
    }

    public Task<int> CountSlaAtRiskAsync(CancellationToken ct) =>
        Set.CountAsync(t =>
            t.SlaDeadline != null &&
            t.SlaDeadline < DateTime.UtcNow.AddHours(4) &&
            t.Status != Domain.Enums.TicketStatus.Resolved &&
            t.Status != Domain.Enums.TicketStatus.Closed, ct);

    public Task<int> CountOpenAsync(CancellationToken ct) =>
        Set.CountAsync(t =>
            t.Status != Domain.Enums.TicketStatus.Resolved &&
            t.Status != Domain.Enums.TicketStatus.Closed, ct);
}

// ── Reviews ───────────────────────────────────────────────────────
public class ReviewRepository(YazSatDbContext db) : Repository<Review>(db), IReviewRepository
{
    public Task<Review?> GetByOrderIdAsync(Guid orderId, CancellationToken ct) =>
        Set.FirstOrDefaultAsync(r => r.OrderId == orderId, ct);

    public async Task<(IEnumerable<Review> Items, int Total)> ListByProductAsync(
        Guid productId, int page, int size, CancellationToken ct)
    {
        var q = Set.Include(r => r.Reviewer).Where(r => r.ProductId == productId);
        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(r => r.CreatedAt)
            .Skip((page - 1) * size).Take(size).ToListAsync(ct);
        return (items, total);
    }
}

// ── SellerProfile ─────────────────────────────────────────────────
public class SellerProfileRepository(YazSatDbContext db)
    : Repository<SellerProfile>(db), ISellerProfileRepository
{
    public Task<SellerProfile?> GetByUserIdAsync(Guid userId, CancellationToken ct) =>
        Set.Include(s => s.User).FirstOrDefaultAsync(s => s.UserId == userId, ct);
}
