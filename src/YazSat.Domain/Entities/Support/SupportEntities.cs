using YazSat.Domain.Common;
using YazSat.Domain.Entities.Catalog;
using YazSat.Domain.Entities.Commerce;
using YazSat.Domain.Entities.Core;
using YazSat.Domain.Enums;
using YazSat.Domain.Events;
using YazSat.Domain.Exceptions;
namespace YazSat.Domain.Entities.Support;

public class Ticket : BaseEntity
{
    public string TicketNumber { get; private set; } = "";
    public Guid? OrderId { get; private set; }
    public Guid ProductId { get; private set; }
    public Guid RequesterId { get; private set; }
    public Guid? AssigneeId { get; private set; }
    public TicketStatus Status { get; private set; } = TicketStatus.Open;
    public TicketPriority Priority { get; private set; } = TicketPriority.Normal;
    public string Subject { get; private set; } = default!;
    public DateTime? SlaDeadline { get; private set; }
    public DateTime? FirstResponseAt { get; private set; }
    public DateTime? ResolvedAt { get; private set; }
    public bool SlaBreached { get; private set; }
    public string Channel { get; private set; } = "platform";
    public string[] Tags { get; private set; } = [];
    public Order? Order { get; private set; }
    public Product Product { get; private set; } = default!;
    public User Requester { get; private set; } = default!;
    public User? Assignee { get; private set; }
    public ICollection<TicketMessage> Messages { get; private set; } = [];
    private Ticket() { }
    public static Ticket Create(Guid productId, Guid requesterId, string subject, TicketPriority priority = TicketPriority.Normal, Guid? orderId = null, int slaHours = 48)
    {
        var deadline = priority switch { TicketPriority.Critical => DateTime.UtcNow.AddHours(4), TicketPriority.High => DateTime.UtcNow.AddHours(8), _ => DateTime.UtcNow.AddHours(slaHours) };
        var t = new Ticket { ProductId = productId, RequesterId = requesterId, OrderId = orderId, Subject = subject.Trim(), Priority = priority, SlaDeadline = deadline };
        t.AddDomainEvent(new TicketCreatedEvent(t.Id, requesterId, priority.ToString()));
        return t;
    }
    public void Assign(Guid assigneeId) { AssigneeId = assigneeId; if (Status == TicketStatus.Open) Status = TicketStatus.InProgress; AddDomainEvent(new TicketAssignedEvent(Id, assigneeId)); }
    public void Resolve() { if (Status == TicketStatus.Resolved || Status == TicketStatus.Closed) throw new BusinessRuleException("Ticket zaten kapali."); Status = TicketStatus.Resolved; ResolvedAt = DateTime.UtcNow; AddDomainEvent(new TicketResolvedEvent(Id, DateTime.UtcNow - CreatedAt)); }
    public void Close() { if (Status != TicketStatus.Resolved) throw new BusinessRuleException("Sadece cozulen ticketlar kapatiabilir."); Status = TicketStatus.Closed; }
    public void UpdateStatus(TicketStatus s) { if (Status == TicketStatus.Closed) throw new BusinessRuleException("Kapali ticket yeniden acilamaz."); Status = s; if (s == TicketStatus.Resolved) ResolvedAt = DateTime.UtcNow; }
    public void CheckSla() { if (!SlaBreached && SlaDeadline.HasValue && DateTime.UtcNow > SlaDeadline && Status != TicketStatus.Resolved && Status != TicketStatus.Closed) { SlaBreached = true; AddDomainEvent(new TicketSlaBreachedEvent(Id, SlaDeadline.Value)); } }
}

public class TicketMessage : BaseEntity
{
    public Guid TicketId { get; private set; }
    public Guid SenderId { get; private set; }
    public string MessageType { get; private set; } = "text";
    public string? Content { get; private set; }
    public string? FileUrl { get; private set; }
    public bool IsInternal { get; private set; }
    public Ticket Ticket { get; private set; } = default!;
    public User Sender { get; private set; } = default!;
    private TicketMessage() { }
    public static TicketMessage CreateText(Guid ticketId, Guid senderId, string content, bool isInternal = false) =>
        new() { TicketId = ticketId, SenderId = senderId, Content = content, IsInternal = isInternal, MessageType = "text" };
    public static TicketMessage CreateFile(Guid ticketId, Guid senderId, string fileUrl) =>
        new() { TicketId = ticketId, SenderId = senderId, FileUrl = fileUrl, MessageType = "file" };
}

public class Review : BaseEntity
{
    public Guid OrderId { get; private set; }
    public Guid ReviewerId { get; private set; }
    public Guid ProductId { get; private set; }
    public int Rating { get; private set; }
    public string? Title { get; private set; }
    public string? Body { get; private set; }
    public bool IsVerified { get; private set; }
    public string? DeveloperReply { get; private set; }
    public DateTime? RepliedAt { get; private set; }
    public int HelpfulCount { get; private set; }
    public Guid? ModeratedBy { get; private set; }
    public Order Order { get; private set; } = default!;
    public User Reviewer { get; private set; } = default!;
    public Product Product { get; private set; } = default!;
    private Review() { }
    public static Review Create(Guid orderId, Guid reviewerId, Guid productId, int rating, string? title = null, string? body = null)
    {
        if (rating < 1 || rating > 5) throw new BusinessRuleException("Puan 1-5 arasinda olmali.");
        var r = new Review { OrderId = orderId, ReviewerId = reviewerId, ProductId = productId, Rating = rating, Title = title?.Trim(), Body = body?.Trim(), IsVerified = true };
        r.AddDomainEvent(new ReviewSubmittedEvent(r.Id, productId, rating));
        return r;
    }
    public void AddDeveloperReply(string reply) { if (!string.IsNullOrWhiteSpace(DeveloperReply)) throw new BusinessRuleException("Yanit zaten mevcut."); DeveloperReply = reply.Trim(); RepliedAt = DateTime.UtcNow; }
    public void IncrementHelpful() => HelpfulCount++;
}
