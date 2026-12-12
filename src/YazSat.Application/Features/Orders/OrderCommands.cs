using MediatR;
using YazSat.Application.Common.Models;
using YazSat.Application.Features.Orders;
using YazSat.Domain.Entities.Commerce;
using YazSat.Domain.Enums;
using YazSat.Domain.Exceptions;
using YazSat.Domain.Interfaces.Repositories;
using YazSat.Domain.Interfaces.Services;

namespace YazSat.Application.Features.Orders;

// ── List Orders ───────────────────────────────────────────────────
public record GetOrdersQuery(int Page, int Size, string? Status, Guid? CustomerId) : IRequest<PaginatedResult<OrderDto>>;

public class GetOrdersQueryHandler(IUnitOfWork uow) : IRequestHandler<GetOrdersQuery, PaginatedResult<OrderDto>>
{
    public async Task<PaginatedResult<OrderDto>> Handle(GetOrdersQuery q, CancellationToken ct)
    {
        OrderStatus? status = null;
        if (!string.IsNullOrEmpty(q.Status) && Enum.TryParse<OrderStatus>(q.Status, true, out var s)) status = s;
        var (items, total) = await uow.Orders.GetPagedAsync(q.Page, q.Size, q.CustomerId, status, ct);
        return PaginatedResult<OrderDto>.Create(items.Select(MapToDto), total, q.Page, q.Size);
    }

    public static OrderDto MapToDto(Order o) => new(
        o.Id, o.OrderNumber, o.Status, o.TotalAmount, o.PlatformFee,
        o.DeveloperAmount, o.SellerCommission, o.TaxAmount,
        o.Currency, o.PaymentProvider, o.ProviderRef, o.PaidAt, o.CreatedAt,
        o.Customer?.Email ?? "", o.Customer?.DisplayName ?? "",
        o.Product?.Title ?? "", o.Seller?.DisplayName);
}

// ── Get Order ─────────────────────────────────────────────────────
public record GetOrderQuery(Guid OrderId, Guid? RequesterId, bool IsAdmin) : IRequest<OrderDto>;

public class GetOrderQueryHandler(IUnitOfWork uow) : IRequestHandler<GetOrderQuery, OrderDto>
{
    public async Task<OrderDto> Handle(GetOrderQuery q, CancellationToken ct)
    {
        var o = await uow.Orders.GetWithDetailsAsync(q.OrderId, ct)
            ?? throw new NotFoundException("Siparis", q.OrderId);
        if (!q.IsAdmin && o.CustomerId != q.RequesterId) throw new UnauthorizedException();
        return GetOrdersQueryHandler.MapToDto(o);
    }
}

// ── Create Order ──────────────────────────────────────────────────
public record CreateOrderCommand(Guid CustomerId, CreateOrderRequest Request) : IRequest<OrderDto>;

public class CreateOrderCommandHandler(IUnitOfWork uow, IPaymentService payment, IEmailService email)
    : IRequestHandler<CreateOrderCommand, OrderDto>
{
    public async Task<OrderDto> Handle(CreateOrderCommand cmd, CancellationToken ct)
    {
        var product = await uow.Products.GetByIdAsync(cmd.Request.ProductId, ct)
            ?? throw new NotFoundException("Urun", cmd.Request.ProductId);
        if (product.Status != Domain.Enums.ProductStatus.Published)
            throw new BusinessRuleException("Sadece yayinda olan urunler satin alinabilir.");

        var order = Order.Create(cmd.CustomerId, product.Id, product.Price, cmd.Request.SellerId, cmd.Request.SupportPlanId);
        await uow.Orders.AddAsync(order, ct);
        await uow.SaveChangesAsync(ct);

        var payReq = new PaymentRequest(order.Id, order.TotalAmount, "TRY", "", "", cmd.Request.CardToken);
        var result = await payment.CreatePaymentAsync(payReq, ct);

        if (result.Success && result.ProviderRef is not null)
        {
            order.MarkAsPaid(result.ProviderRef);
            uow.Orders.Update(order);
            await uow.SaveChangesAsync(ct);
        }
        else
        {
            order.MarkAsFailed();
            uow.Orders.Update(order);
            await uow.SaveChangesAsync(ct);
            throw new BusinessRuleException(result.ErrorMessage ?? "Odeme basarisiz.");
        }

        return GetOrdersQueryHandler.MapToDto(order);
    }
}

// ── Dashboard Stats ───────────────────────────────────────────────
public record GetDashboardStatsQuery : IRequest<Domain.Interfaces.Repositories.DashboardStats>;

public class GetDashboardStatsQueryHandler(IUnitOfWork uow) : IRequestHandler<GetDashboardStatsQuery, Domain.Interfaces.Repositories.DashboardStats>
{
    public async Task<Domain.Interfaces.Repositories.DashboardStats> Handle(GetDashboardStatsQuery q, CancellationToken ct) =>
        await uow.Orders.GetDashboardStatsAsync(ct);
}
