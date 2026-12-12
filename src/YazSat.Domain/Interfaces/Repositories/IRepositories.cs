using YazSat.Domain.Common;
using YazSat.Domain.Entities.Catalog;
using YazSat.Domain.Entities.Commerce;
using YazSat.Domain.Entities.Core;
using YazSat.Domain.Entities.Partner;
using YazSat.Domain.Entities.Support;
using YazSat.Domain.Enums;
namespace YazSat.Domain.Interfaces.Repositories;

public interface IRepository<T> where T : BaseEntity
{
    Task<T?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task AddAsync(T entity, CancellationToken ct = default);
    void Update(T entity);
    void Remove(T entity);
}

public interface IUnitOfWork : IDisposable
{
    IUserRepository Users { get; }
    IProductRepository Products { get; }
    IOrderRepository Orders { get; }
    ITicketRepository Tickets { get; }
    IReviewRepository Reviews { get; }
    ISellerRepository Sellers { get; }
    ICategoryRepository Categories { get; }
    Task<int> SaveChangesAsync(CancellationToken ct = default);
    Task BeginTransactionAsync(CancellationToken ct = default);
    Task CommitAsync(CancellationToken ct = default);
    Task RollbackAsync(CancellationToken ct = default);
}

public interface IUserRepository : IRepository<User>
{
    Task<User?> GetByEmailAsync(string email, CancellationToken ct = default);
    Task<User?> GetWithRolesAsync(Guid id, CancellationToken ct = default);
    Task<bool> EmailExistsAsync(string email, CancellationToken ct = default);
    Task<(IEnumerable<User> Items, int Total)> ListAsync(string? search, string? role, int page, int size, CancellationToken ct = default);
    Task AddRoleAsync(Guid userId, Guid roleId, CancellationToken ct = default);
    Task<Role?> GetRoleByNameAsync(string name, CancellationToken ct = default);
    Task<Session?> GetValidSessionAsync(string tokenHash, CancellationToken ct = default);
    Task AddSessionAsync(Session session, CancellationToken ct = default);
    Task RevokeSessionAsync(string tokenHash, CancellationToken ct = default);
}

public interface IProductRepository : IRepository<Product>
{
    Task<Product?> GetBySlugAsync(string slug, CancellationToken ct = default);
    Task<Product?> GetWithDetailsAsync(Guid id, CancellationToken ct = default);
    Task<bool> SlugExistsAsync(string slug, Guid? excludeId = null, CancellationToken ct = default);
    Task<(IEnumerable<Product> Items, int Total)> ListAsync(string? search, ProductStatus? status, Guid? developerId, Guid? categoryId, int page, int size, string sortBy = "createdAt", CancellationToken ct = default);
}

public interface IOrderRepository : IRepository<Order>
{
    Task<Order?> GetByOrderNumberAsync(string orderNumber, CancellationToken ct = default);
    Task<Order?> GetWithDetailsAsync(Guid id, CancellationToken ct = default);
    Task<(IEnumerable<Order> Items, int Total)> ListAsync(Guid? customerId, OrderStatus? status, int page, int size, CancellationToken ct = default);
    Task<bool> HasPurchasedAsync(Guid customerId, Guid productId, CancellationToken ct = default);
    Task<DashboardStats> GetDashboardStatsAsync(CancellationToken ct = default);
}

public interface ITicketRepository : IRepository<Ticket>
{
    Task<Ticket?> GetWithMessagesAsync(Guid id, CancellationToken ct = default);
    Task<(IEnumerable<Ticket> Items, int Total)> ListAsync(Guid? requesterId, TicketStatus? status, TicketPriority? priority, bool slaRiskOnly, int page, int size, CancellationToken ct = default);
    Task AddMessageAsync(TicketMessage message, CancellationToken ct = default);
}

public interface IReviewRepository : IRepository<Review>
{
    Task<Review?> GetByOrderIdAsync(Guid orderId, CancellationToken ct = default);
    Task<(IEnumerable<Review> Items, int Total)> ListByProductAsync(Guid productId, int page, int size, CancellationToken ct = default);
}

public interface ISellerRepository : IRepository<SellerProfile>
{
    Task<SellerProfile?> GetByUserIdAsync(Guid userId, CancellationToken ct = default);
    Task<SellerProfile?> GetWithPortfolioAsync(Guid userId, CancellationToken ct = default);
}

public interface ICategoryRepository : IRepository<Category>
{
    Task<IEnumerable<Category>> GetAllActiveAsync(CancellationToken ct = default);
    Task<Category?> GetBySlugAsync(string slug, CancellationToken ct = default);
}

public record DashboardStats(decimal TotalRevenue, decimal RevenueGrowthRate, int TotalOrders, decimal OrdersGrowthRate, int TotalProducts, decimal ProductsGrowthRate, int TotalUsers, decimal UsersGrowthRate, int PendingReviews, int OpenTickets, int SlaAtRisk, IEnumerable<RevenuePoint> RevenueChart);
public record RevenuePoint(string Date, decimal Revenue, int Orders);
