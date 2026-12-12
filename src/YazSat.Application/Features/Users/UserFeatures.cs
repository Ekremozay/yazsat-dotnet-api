using MediatR;
using YazSat.Application.Common.Models;
using YazSat.Domain.Exceptions;
using YazSat.Domain.Interfaces.Repositories;

namespace YazSat.Application.Features.Users;

// ── DTOs ──────────────────────────────────────────────────────────
public record UserDto(
    Guid Id, string Email, string DisplayName,
    string? AvatarUrl, bool IsActive, bool IsVerified,
    DateTime CreatedAt, DateTime? LastLoginAt,
    IEnumerable<string> Roles);

// ── List Users ────────────────────────────────────────────────────
public record ListUsersQuery(string? Search, string? Role, int Page = 1, int Size = 20)
    : IRequest<ApiResponse<PagedResult<UserDto>>>;

public class ListUsersHandler(IUnitOfWork uow)
    : IRequestHandler<ListUsersQuery, ApiResponse<PagedResult<UserDto>>>
{
    public async Task<ApiResponse<PagedResult<UserDto>>> Handle(
        ListUsersQuery q, CancellationToken ct)
    {
        var (items, total) = await uow.Users.ListAsync(q.Search, q.Role, q.Page, q.Size, ct);
        var dtos = items.Select(u => new UserDto(
            u.Id, u.Email, u.DisplayName, u.AvatarUrl,
            u.IsActive, u.EmailVerifiedAt.HasValue,
            u.CreatedAt, u.LastLoginAt,
            u.UserRoles.Select(ur => ur.Role.Name)));
        return ApiResponse<PagedResult<UserDto>>.Ok(
            PagedResult<UserDto>.Create(dtos, total, q.Page, q.Size));
    }
}

// ── Toggle Active ─────────────────────────────────────────────────
public record ToggleUserActiveCommand(Guid TargetUserId, Guid RequesterId, bool IsActive)
    : IRequest<ApiResponse>;

public class ToggleUserActiveHandler(IUnitOfWork uow)
    : IRequestHandler<ToggleUserActiveCommand, ApiResponse>
{
    public async Task<ApiResponse> Handle(ToggleUserActiveCommand cmd, CancellationToken ct)
    {
        if (cmd.TargetUserId == cmd.RequesterId)
            return ApiResponse.Fail("Kendi hesabınızı pasif edemezsiniz.");

        var user = await uow.Users.GetByIdAsync(cmd.TargetUserId, ct)
            ?? throw new NotFoundException("User", cmd.TargetUserId);

        if (cmd.IsActive) user.Restore(); else user.SoftDelete();
        uow.Users.Update(user);
        await uow.SaveChangesAsync(ct);
        return ApiResponse.Ok(cmd.IsActive ? "Kullanıcı aktif edildi." : "Kullanıcı pasif edildi.");
    }
}

// ── Dashboard Stats ───────────────────────────────────────────────
namespace YazSat.Application.Features.Dashboard;

public record DashboardStatsDto(
    decimal TotalRevenue, double RevenueGrowthRate,
    int TotalOrders, double OrdersGrowthRate,
    int TotalProducts, double ProductsGrowthRate,
    int TotalUsers, double UsersGrowthRate,
    int PendingReviews, int OpenTickets, int SlaAtRisk,
    IEnumerable<RevenueChartDto> RevenueChart);

public record RevenueChartDto(string Date, decimal Revenue, int Orders);

public record GetDashboardStatsQuery : IRequest<ApiResponse<DashboardStatsDto>>;

public class GetDashboardStatsHandler(IUnitOfWork uow, IProductRepository products)
    : IRequestHandler<GetDashboardStatsQuery, ApiResponse<DashboardStatsDto>>
{
    public async Task<ApiResponse<DashboardStatsDto>> Handle(
        GetDashboardStatsQuery _, CancellationToken ct)
    {
        var now      = DateTime.UtcNow;
        var monthStart  = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var prevStart   = monthStart.AddMonths(-1);

        var revThisMonth = await uow.Orders.GetTotalRevenueAsync(monthStart, now, ct);
        var revLastMonth = await uow.Orders.GetTotalRevenueAsync(prevStart, monthStart, ct);
        var revGrowth    = revLastMonth == 0 ? 0
            : (double)((revThisMonth - revLastMonth) / revLastMonth * 100);

        var ordersThisMonth = await uow.Orders.GetCountByStatusAsync("paid", ct);
        var pendingReviews  = await products.CountPendingReviewAsync(ct);
        var openTickets     = await uow.Tickets.CountOpenAsync(ct);
        var slaAtRisk       = await uow.Tickets.CountSlaAtRiskAsync(ct);

        var stats = new DashboardStatsDto(
            revThisMonth, Math.Round(revGrowth, 1),
            ordersThisMonth, 0,
            0, 0, 0, 0,
            pendingReviews, openTickets, slaAtRisk,
            []);

        return ApiResponse<DashboardStatsDto>.Ok(stats);
    }
}
