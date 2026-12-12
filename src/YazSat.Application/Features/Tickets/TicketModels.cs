using YazSat.Domain.Enums;

namespace YazSat.Application.Features.Tickets;

public record TicketDto(
    Guid Id, string TicketNumber, string Subject,
    TicketStatus Status, TicketPriority Priority,
    DateTime? SlaDeadline, bool SlaBreached,
    double? HoursRemaining, DateTime? ResolvedAt, DateTime CreatedAt,
    string RequesterEmail, string RequesterName,
    string ProductTitle, string? AssigneeName, string? OrderNumber);

public record TicketDetailDto(
    Guid Id, string TicketNumber, string Subject,
    TicketStatus Status, TicketPriority Priority,
    DateTime? SlaDeadline, bool SlaBreached, DateTime CreatedAt,
    string RequesterEmail, string RequesterName,
    string ProductTitle, string? AssigneeName,
    IEnumerable<TicketMessageDto> Messages);

public record TicketMessageDto(
    Guid Id, string Content, string MessageType,
    bool IsInternal, DateTime CreatedAt, string SenderName);

public record CreateTicketRequest(
    Guid ProductId, string Subject, string Body,
    TicketPriority Priority = TicketPriority.Normal,
    Guid? OrderId = null);

public record ReplyTicketRequest(string Content, bool IsInternal = false);
public record UpdateTicketRequest(TicketStatus? Status, Guid? AssigneeId);
