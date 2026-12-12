using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using YazSat.Application.Features.Dashboard;
using YazSat.Application.Features.Orders;
using YazSat.Application.Features.Tickets;
using YazSat.Application.Features.Users;
using YazSat.Domain.Interfaces.Services;

namespace YazSat.API.Controllers.V1;

// ── Orders ────────────────────────────────────────────────────────
[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public class OrdersController(IMediator mediator, ICurrentUserService currentUser) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] string? status,
        [FromQuery] int page = 1,
        [FromQuery] int size = 20,
        CancellationToken ct = default)
    {
        var customerId = currentUser.IsAdmin ? null : currentUser.UserId;
        var result     = await mediator.Send(new ListOrdersQuery(customerId, status, page, size), ct);
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        var result = await mediator.Send(
            new GetOrderQuery(id, currentUser.UserId!.Value, currentUser.IsAdmin), ct);
        return Ok(result);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateOrderRequest req, CancellationToken ct)
    {
        var result = await mediator.Send(
            new CreateOrderCommand(currentUser.UserId!.Value, req.ProductId, req.SupportPlanId, req.SellerId), ct);
        return result.Success ? Created($"/api/v1/orders/{result.Data!.OrderId}", result) : BadRequest(result);
    }
}

public record CreateOrderRequest(Guid ProductId, Guid? SupportPlanId = null, Guid? SellerId = null);

// ── Tickets ───────────────────────────────────────────────────────
[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public class TicketsController(IMediator mediator, ICurrentUserService currentUser) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] string? status,
        [FromQuery] string? priority,
        [FromQuery] bool slaRisk = false,
        [FromQuery] int page = 1,
        [FromQuery] int size = 20,
        CancellationToken ct = default)
    {
        var requesterId = currentUser.IsAdmin ? null : currentUser.UserId;
        var result = await mediator.Send(
            new ListTicketsQuery(requesterId, status, priority, slaRisk, page, size), ct);
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        var result = await mediator.Send(
            new GetTicketQuery(id, currentUser.UserId!.Value, currentUser.IsAdmin), ct);
        return Ok(result);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateTicketRequest req, CancellationToken ct)
    {
        var result = await mediator.Send(new CreateTicketCommand(
            req.ProductId, currentUser.UserId!.Value,
            req.Subject, req.Priority, req.OrderId), ct);
        return result.Success ? Created($"/api/v1/tickets/{result.Data!.Id}", result) : BadRequest(result);
    }

    [HttpPost("{id:guid}/messages")]
    public async Task<IActionResult> AddMessage(
        Guid id, [FromBody] AddMessageRequest req, CancellationToken ct)
    {
        var result = await mediator.Send(new AddMessageCommand(
            id, currentUser.UserId!.Value, req.Content, req.IsInternal && currentUser.IsAdmin), ct);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPatch("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateTicketRequest req, CancellationToken ct)
    {
        var result = await mediator.Send(new UpdateTicketCommand(
            id, currentUser.UserId!.Value, currentUser.IsAdmin,
            req.Status, req.AssigneeId), ct);
        return result.Success ? Ok(result) : BadRequest(result);
    }
}

public record CreateTicketRequest(
    Guid ProductId, string Subject,
    string Priority = "normal", Guid? OrderId = null);

public record AddMessageRequest(string Content, bool IsInternal = false);
public record UpdateTicketRequest(string? Status = null, Guid? AssigneeId = null);

// ── Users ─────────────────────────────────────────────────────────
[ApiController]
[Route("api/v1/[controller]")]
[Authorize(Roles = "admin")]
public class UsersController(IMediator mediator, ICurrentUserService currentUser) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] string? search,
        [FromQuery] string? role,
        [FromQuery] int page = 1,
        [FromQuery] int size = 20,
        CancellationToken ct = default)
    {
        var result = await mediator.Send(new ListUsersQuery(search, role, page, size), ct);
        return Ok(result);
    }

    [HttpPatch("{id:guid}/toggle-active")]
    public async Task<IActionResult> ToggleActive(Guid id, [FromBody] ToggleActiveRequest req, CancellationToken ct)
    {
        var result = await mediator.Send(
            new ToggleUserActiveCommand(id, currentUser.UserId!.Value, req.IsActive), ct);
        return result.Success ? Ok(result) : BadRequest(result);
    }
}

public record ToggleActiveRequest(bool IsActive);

// ── Dashboard ─────────────────────────────────────────────────────
[ApiController]
[Route("api/v1/[controller]")]
[Authorize(Roles = "admin")]
public class DashboardController(IMediator mediator) : ControllerBase
{
    [HttpGet("stats")]
    public async Task<IActionResult> Stats(CancellationToken ct)
    {
        var result = await mediator.Send(new GetDashboardStatsQuery(), ct);
        return Ok(result);
    }
}
