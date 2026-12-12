using Microsoft.EntityFrameworkCore;
using YazSat.Domain.Entities.Commerce;
using YazSat.Domain.Enums;
using YazSat.Domain.Interfaces.Repositories;
using YazSat.Infrastructure.Persistence;

namespace YazSat.Infrastructure.Persistence.Repositories;

public class OrderRepository(YazSatDbContext db) : IOrderRepository
{
    public async Task<Order?> GetByIdAsync(Guid id, CancellationToken ct = default) => await db.Orders.FindAsync([id], ct);

    public async Task<Order?> GetByOrderNumberAsync(string orderNumber, CancellationToken ct = default) =>
        await db.Orders.Include(o => o.Customer).Include(o => o.Product).Include(o => o.Seller)
            .FirstOrDefaultAsync(o => o.OrderNumber == orderNumber, ct);

    public async Task<Order?> GetWithDetailsAsync(Guid id, CancellationToken ct = default) =>
        await db.Orders
            .Include(o => o.Customer).Include(o => o.Product).Include(o => o.Seller).Include(o => o.SupportPlan)
            .FirstOrDefaultAsync(o => o.Id == id, ct);

    public async Task<(IEnumerable<Order> Items, int Total)> GetPagedAsync(
        int page, int size, Guid? customerId, OrderStatus? status, CancellationToken ct = default)
    {
        var q = db.Orders.Include(o => o.Customer).Include(o => o.Product).Include(o => o.Seller).AsQueryable();
        if (customerId.HasValue) q = q.Where(o => o.CustomerId == customerId);
        if (status.HasValue) q = q.Where(o => o.Status == status);
        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(o => o.CreatedAt).Skip((page - 1) * size).Take(size).ToListAsync(ct);
        return (items, total);
    }

    public async Task<DashboardStats> GetDashboardStatsAsync(CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var thisMonth = new DateTime(now.Year, now.Month, 1);
        var lastMonth = thisMonth.AddMonths(-1);

        var totalRevenue = await db.Orders.Where(o => o.Status == OrderStatus.Paid).SumAsync(o => (decimal?)o.TotalAmount, ct) ?? 0;
        var lastMonthRevenue = await db.Orders.Where(o => o.Status == OrderStatus.Paid && o.PaidAt >= lastMonth && o.PaidAt < thisMonth).SumAsync(o => (decimal?)o.TotalAmount, ct) ?? 0;
        var thisMonthRevenue = await db.Orders.Where(o => o.Status == OrderStatus.Paid && o.PaidAt >= thisMonth).SumAsync(o => (decimal?)o.TotalAmount, ct) ?? 0;
        var revenueGrowth = lastMonthRevenue > 0 ? Math.Round((thisMonthRevenue - lastMonthRevenue) / lastMonthRevenue * 100, 1) : 0;

        var totalOrders = await db.Orders.CountAsync(ct);
        var totalProducts = await db.Products.CountAsync(ct);
        var totalUsers = await db.Users.CountAsync(ct);
        var pendingReviews = await db.Products.CountAsync(p => p.Status == ProductStatus.PendingReview, ct);
        var openTickets = await db.Tickets.CountAsync(t => t.Status == TicketStatus.Open || t.Status == TicketStatus.InProgress, ct);
        var slaAtRisk = await db.Tickets.CountAsync(t =>
            t.SlaDeadline != null && t.SlaDeadline < DateTime.UtcNow.AddHours(4) &&
            t.Status != TicketStatus.Resolved && t.Status != TicketStatus.Closed, ct);

        var chart = await db.Orders
            .Where(o => o.Status == OrderStatus.Paid && o.PaidAt >= now.AddMonths(-6))
            .GroupBy(o => new { o.PaidAt!.Value.Year, o.PaidAt.Value.Month })
            .Select(g => new RevenueChartPoint(
                $"{g.Key.Year}-{g.Key.Month:D2}",
                g.Sum(o => o.TotalAmount),
                g.Count()))
            .OrderBy(x => x.Date)
            .ToListAsync(ct);

        return new DashboardStats(totalRevenue, revenueGrowth, totalOrders, 0, totalProducts, 0, totalUsers, 0, pendingReviews, openTickets, slaAtRisk, chart);
    }

    public async Task AddAsync(Order entity, CancellationToken ct = default) => await db.Orders.AddAsync(entity, ct);
    public void Update(Order entity) => db.Orders.Update(entity);
    public void Remove(Order entity) => db.Orders.Remove(entity);
}
