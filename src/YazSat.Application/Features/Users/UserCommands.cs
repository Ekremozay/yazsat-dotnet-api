using MediatR;
using YazSat.Application.Common.Models;
using YazSat.Domain.Entities.Core;
using YazSat.Domain.Exceptions;
using YazSat.Domain.Interfaces.Repositories;

namespace YazSat.Application.Features.Users;

public record UserDto(
    Guid Id, string Email, string DisplayName, bool IsActive,
    bool IsVerified, DateTime CreatedAt, DateTime? LastLoginAt,
    IEnumerable<string> Roles);

public record GetUsersQuery(int Page, int Size, string? Search, string? Role) : IRequest<PaginatedResult<UserDto>>;

public class GetUsersQueryHandler(IUnitOfWork uow) : IRequestHandler<GetUsersQuery, PaginatedResult<UserDto>>
{
    public async Task<PaginatedResult<UserDto>> Handle(GetUsersQuery q, CancellationToken ct)
    {
        var (items, total) = await uow.Users.GetPagedAsync(q.Page, q.Size, q.Search, q.Role, ct);
        return PaginatedResult<UserDto>.Create(items.Select(MapToDto), total, q.Page, q.Size);
    }

    public static UserDto MapToDto(User u) => new(
        u.Id, u.Email, u.DisplayName, u.IsActive,
        u.EmailVerifiedAt.HasValue, u.CreatedAt, u.LastLoginAt,
        u.UserRoles.Select(ur => ur.Role.Name));
}

public record GetMeQuery(Guid UserId) : IRequest<UserDto>;

public class GetMeQueryHandler(IUnitOfWork uow) : IRequestHandler<GetMeQuery, UserDto>
{
    public async Task<UserDto> Handle(GetMeQuery q, CancellationToken ct)
    {
        var user = await uow.Users.GetWithRolesAsync(q.UserId, ct) ?? throw new NotFoundException("Kullanici", q.UserId);
        return GetUsersQueryHandler.MapToDto(user);
    }
}

public record ToggleUserActiveCommand(Guid TargetUserId, Guid RequesterId, bool IsActive) : IRequest;

public class ToggleUserActiveCommandHandler(IUnitOfWork uow) : IRequestHandler<ToggleUserActiveCommand>
{
    public async Task Handle(ToggleUserActiveCommand cmd, CancellationToken ct)
    {
        if (cmd.TargetUserId == cmd.RequesterId && !cmd.IsActive)
            throw new BusinessRuleException("Kendi hesabinizi pasif edemezsiniz.");
        var user = await uow.Users.GetByIdAsync(cmd.TargetUserId, ct) ?? throw new NotFoundException("Kullanici", cmd.TargetUserId);
        if (cmd.IsActive) user.Restore(); else user.SoftDelete();
        uow.Users.Update(user);
        await uow.SaveChangesAsync(ct);
    }
}
