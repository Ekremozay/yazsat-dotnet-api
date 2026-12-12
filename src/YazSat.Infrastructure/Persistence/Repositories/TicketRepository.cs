using Microsoft.EntityFrameworkCore;
using YazSat.Domain.Entities.Support;
using YazSat.Domain.Enums;
using YazSat.Domain.Interfaces.Repositories;
using YazSat.Infrastructure.Persistence;

namespace YazSat.Infrastructure.Persistence.Repositories;

public class TicketRepository(YazSatDbContext db) : ITicketRepository
{
    public async Task<Ticket?> GetByIdAsync(Guid id, CancellationToken ct = default) => await db.Tickets.FindAsync([id], ct);

    public async Task<Ticket?> GetWithMessagesAsync(Guid id, CancellationToken ct = default) =>
        await db.Tickets
            .Include(t => t.Requester).Include(t => t.Assignee)
            .Include(t => t.Product).Include(t => t.Order)
            .Include(t => t.Messages).ThenInclude(m => m.Sender)
            .FirstOrDefaultAsync(t => t.Id == id, ct);

    public async Task<(IEnumerable<Ticket> Items, int Total)> GetPagedAsync(
        int page, int size, Guid? requesterId, TicketStatus? status,
        TicketPriority? priority, bool slaRisk, CancellationToken ct = default)
    {
        var q = db.Tickets
            .Include(t => t.Requester).Include(t => t.Assignee)
            .Include(t => t.Product).Include(t => t.Order)
            .AsQueryable();

        if (requesterId.HasValue) q = q.Where(t => t.RequesterId == requesterId);
        if (status.HasValue) q = q.Where(t => t.Status == status);
        if (priority.HasValue) q = q.Where(t => t.Priority == priority);
        if (slaRisk) q = q.Where(t =>
            (t.SlaDeadline == null || t.SlaDeadline < DateTime.UtcNow.AddHours(4)) &&
            t.Status != TicketStatus.Resolved && t.Status != TicketStatus.Closed);

        // Priority + SLA deadline sort
        q = q.OrderBy(t =>
                t.Priority == TicketPriority.Critical ? 1 :
                t.Priority == TicketPriority.High ? 2 :
                t.Priority == TicketPriority.Normal ? 3 : 4)
             .ThenBy(t => t.SlaDeadline ?? DateTime.MaxValue)
             .ThenByDescending(t => t.CreatedAt);

        var total = await q.CountAsync(ct);
        var items = await q.Skip((page - 1) * size).Take(size).ToListAsync(ct);
        return (items, total);
    }

    public async Task AddAsync(Ticket entity, CancellationToken ct = default) => await db.Tickets.AddAsync(entity, ct);
    public async Task AddMessageAsync(TicketMessage message, CancellationToken ct = default) => await db.TicketMessages.AddAsync(message, ct);
    public void Update(Ticket entity) => db.Tickets.Update(entity);
    public void Remove(Ticket entity) => db.Tickets.Remove(entity);
}
