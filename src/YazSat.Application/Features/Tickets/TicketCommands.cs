using FluentValidation;
using MediatR;
using YazSat.Application.Common.Models;
using YazSat.Application.Features.Tickets;
using YazSat.Domain.Entities.Support;
using YazSat.Domain.Enums;
using YazSat.Domain.Exceptions;
using YazSat.Domain.Interfaces.Repositories;
using YazSat.Domain.Interfaces.Services;

namespace YazSat.Application.Features.Tickets;

// ── List Tickets ──────────────────────────────────────────────────
public record GetTicketsQuery(int Page, int Size, string? Status, string? Priority, bool SlaRisk, Guid? RequesterId, bool IsAdmin)
    : IRequest<PaginatedResult<TicketDto>>;

public class GetTicketsQueryHandler(IUnitOfWork uow) : IRequestHandler<GetTicketsQuery, PaginatedResult<TicketDto>>
{
    public async Task<PaginatedResult<TicketDto>> Handle(GetTicketsQuery q, CancellationToken ct)
    {
        TicketStatus? status = !string.IsNullOrEmpty(q.Status) && Enum.TryParse<TicketStatus>(q.Status, true, out var s) ? s : null;
        TicketPriority? priority = !string.IsNullOrEmpty(q.Priority) && Enum.TryParse<TicketPriority>(q.Priority, true, out var p) ? p : null;
        var requesterId = q.IsAdmin ? null : q.RequesterId;
        var (items, total) = await uow.Tickets.GetPagedAsync(q.Page, q.Size, requesterId, status, priority, q.SlaRisk, ct);
        return PaginatedResult<TicketDto>.Create(items.Select(MapToDto), total, q.Page, q.Size);
    }

    public static TicketDto MapToDto(Ticket t)
    {
        var hoursRemaining = t.SlaDeadline.HasValue
            ? (t.SlaDeadline.Value - DateTime.UtcNow).TotalHours
            : (double?)null;
        return new(t.Id, t.TicketNumber, t.Subject, t.Status, t.Priority,
            t.SlaDeadline, t.SlaBreached, hoursRemaining, t.ResolvedAt, t.CreatedAt,
            t.Requester?.Email ?? "", t.Requester?.DisplayName ?? "",
            t.Product?.Title ?? "", t.Assignee?.DisplayName,
            t.Order?.OrderNumber);
    }
}

// ── Get Ticket Detail ─────────────────────────────────────────────
public record GetTicketQuery(Guid TicketId, Guid? RequesterId, bool IsAdmin) : IRequest<TicketDetailDto>;

public class GetTicketQueryHandler(IUnitOfWork uow) : IRequestHandler<GetTicketQuery, TicketDetailDto>
{
    public async Task<TicketDetailDto> Handle(GetTicketQuery q, CancellationToken ct)
    {
        var t = await uow.Tickets.GetWithMessagesAsync(q.TicketId, ct)
            ?? throw new NotFoundException("Ticket", q.TicketId);
        if (!q.IsAdmin && t.RequesterId != q.RequesterId) throw new UnauthorizedException();
        return new TicketDetailDto(t.Id, t.TicketNumber, t.Subject, t.Status, t.Priority,
            t.SlaDeadline, t.SlaBreached, t.CreatedAt,
            t.Requester?.Email ?? "", t.Requester?.DisplayName ?? "",
            t.Product?.Title ?? "", t.Assignee?.DisplayName,
            t.Messages.OrderBy(m => m.CreatedAt)
                .Where(m => q.IsAdmin || !m.IsInternal)
                .Select(m => new TicketMessageDto(m.Id, m.Content ?? m.FileUrl ?? "", m.MessageType, m.IsInternal, m.CreatedAt, m.Sender?.DisplayName ?? "")));
    }
}

// ── Create Ticket ─────────────────────────────────────────────────
public record CreateTicketCommand(Guid RequesterId, CreateTicketRequest Request) : IRequest<TicketDto>;

public class CreateTicketCommandValidator : AbstractValidator<CreateTicketCommand>
{
    public CreateTicketCommandValidator()
    {
        RuleFor(x => x.Request.Subject).NotEmpty().MaximumLength(300);
        RuleFor(x => x.Request.Body).NotEmpty();
        RuleFor(x => x.Request.ProductId).NotEmpty();
    }
}

public class CreateTicketCommandHandler(IUnitOfWork uow, IEmailService email) : IRequestHandler<CreateTicketCommand, TicketDto>
{
    public async Task<TicketDto> Handle(CreateTicketCommand cmd, CancellationToken ct)
    {
        var ticket = Ticket.Create(cmd.Request.ProductId, cmd.RequesterId, cmd.Request.Subject, cmd.Request.Priority, cmd.Request.OrderId);
        await uow.Tickets.AddAsync(ticket, ct);

        var firstMsg = TicketMessage.CreateText(ticket.Id, cmd.RequesterId, cmd.Request.Body);
        await uow.Tickets.AddMessageAsync(firstMsg, ct);
        await uow.SaveChangesAsync(ct);

        return GetTicketsQueryHandler.MapToDto(ticket);
    }
}

// ── Reply Ticket ──────────────────────────────────────────────────
public record ReplyTicketCommand(Guid TicketId, Guid SenderId, string Content, bool IsInternal, bool IsAdmin) : IRequest;

public class ReplyTicketCommandHandler(IUnitOfWork uow) : IRequestHandler<ReplyTicketCommand>
{
    public async Task Handle(ReplyTicketCommand cmd, CancellationToken ct)
    {
        var ticket = await uow.Tickets.GetByIdAsync(cmd.TicketId, ct)
            ?? throw new NotFoundException("Ticket", cmd.TicketId);
        ticket.RecordFirstResponse();
        var msg = TicketMessage.CreateText(cmd.TicketId, cmd.SenderId, cmd.Content, cmd.IsInternal);
        await uow.Tickets.AddMessageAsync(msg, ct);
        uow.Tickets.Update(ticket);
        await uow.SaveChangesAsync(ct);
    }
}

// ── Update Ticket ─────────────────────────────────────────────────
public record UpdateTicketCommand(Guid TicketId, Guid? AssigneeId, string? Status) : IRequest;

public class UpdateTicketCommandHandler(IUnitOfWork uow) : IRequestHandler<UpdateTicketCommand>
{
    public async Task Handle(UpdateTicketCommand cmd, CancellationToken ct)
    {
        var t = await uow.Tickets.GetByIdAsync(cmd.TicketId, ct) ?? throw new NotFoundException("Ticket", cmd.TicketId);
        if (cmd.AssigneeId.HasValue) t.Assign(cmd.AssigneeId.Value);
        if (!string.IsNullOrEmpty(cmd.Status) && Enum.TryParse<TicketStatus>(cmd.Status, true, out var st))
            t.UpdateStatus(st);
        uow.Tickets.Update(t);
        await uow.SaveChangesAsync(ct);
    }
}
