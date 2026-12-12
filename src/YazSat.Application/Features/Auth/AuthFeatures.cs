using FluentValidation;
using MediatR;
using YazSat.Application.Common.Models;
using YazSat.Domain.Entities.Core;
using YazSat.Domain.Exceptions;
using YazSat.Domain.Interfaces.Repositories;
using YazSat.Domain.Interfaces.Services;
namespace YazSat.Application.Features.Auth;

public record AuthTokenDto(string AccessToken, string RefreshToken, DateTime ExpiresAt, Guid UserId, string Email, string DisplayName, IEnumerable<string> Roles);

// ── Register ─────────────────────────────────────────────────────
public record RegisterCommand(string Email, string Password, string DisplayName) : IRequest<ApiResponse<AuthTokenDto>>;
public class RegisterValidator : AbstractValidator<RegisterCommand>
{
    public RegisterValidator() {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(255);
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8).Matches("[A-Z]").Matches("\d");
        RuleFor(x => x.DisplayName).NotEmpty().MaximumLength(100);
    }
}
public class RegisterHandler(IUnitOfWork uow, IAuthService auth, IEmailService email) : IRequestHandler<RegisterCommand, ApiResponse<AuthTokenDto>>
{
    public async Task<ApiResponse<AuthTokenDto>> Handle(RegisterCommand cmd, CancellationToken ct)
    {
        if (await uow.Users.EmailExistsAsync(cmd.Email, ct)) throw new ConflictException("Bu e-posta zaten kayitli.");
        var user = User.Create(cmd.Email, auth.HashPassword(cmd.Password), cmd.DisplayName);
        await uow.Users.AddAsync(user, ct);
        var role = await uow.Users.GetRoleByNameAsync("customer", ct) ?? throw new NotFoundException("Role","customer");
        await uow.Users.AddRoleAsync(user.Id, role.Id, ct);
        await uow.SaveChangesAsync(ct);
        var tokens = auth.GenerateTokens(user, ["customer"]);
        var session = Session.Create(user.Id, auth.HashToken(tokens.AccessToken), auth.HashToken(tokens.RefreshToken), tokens.ExpiresAt);
        await uow.Users.AddSessionAsync(session, ct);
        await uow.SaveChangesAsync(ct);
        await email.SendWelcomeAsync(user.Email, user.DisplayName, ct);
        return ApiResponse<AuthTokenDto>.Ok(new(tokens.AccessToken, tokens.RefreshToken, tokens.ExpiresAt, user.Id, user.Email, user.DisplayName, ["customer"]), "Kayit basarili!");
    }
}

// ── Login ────────────────────────────────────────────────────────
public record LoginCommand(string Email, string Password) : IRequest<ApiResponse<AuthTokenDto>>;
public class LoginValidator : AbstractValidator<LoginCommand>
{
    public LoginValidator() { RuleFor(x => x.Email).NotEmpty().EmailAddress(); RuleFor(x => x.Password).NotEmpty(); }
}
public class LoginHandler(IUnitOfWork uow, IAuthService auth) : IRequestHandler<LoginCommand, ApiResponse<AuthTokenDto>>
{
    public async Task<ApiResponse<AuthTokenDto>> Handle(LoginCommand cmd, CancellationToken ct)
    {
        var user = await uow.Users.GetByEmailAsync(cmd.Email, ct) ?? throw new UnauthorizedException("E-posta veya sifre hatali.");
        if (!user.IsActive) throw new UnauthorizedException("Hesabiniz askiya alindi.");
        if (user.IsLocked) throw new UnauthorizedException("Hesabiniz kilitli. Lutfen bekleyin.");
        if (!auth.VerifyPassword(cmd.Password, user.PasswordHash)) {
            user.RecordFailedLogin(); uow.Users.Update(user); await uow.SaveChangesAsync(ct);
            throw new UnauthorizedException("E-posta veya sifre hatali.");
        }
        var withRoles = await uow.Users.GetWithRolesAsync(user.Id, ct) ?? user;
        var roles = withRoles.UserRoles.Select(ur => ur.Role.Name).ToList();
        user.RecordLogin(); uow.Users.Update(user);
        var tokens = auth.GenerateTokens(user, roles);
        var session = Session.Create(user.Id, auth.HashToken(tokens.AccessToken), auth.HashToken(tokens.RefreshToken), tokens.ExpiresAt);
        await uow.Users.AddSessionAsync(session, ct);
        await uow.SaveChangesAsync(ct);
        return ApiResponse<AuthTokenDto>.Ok(new(tokens.AccessToken, tokens.RefreshToken, tokens.ExpiresAt, user.Id, user.Email, user.DisplayName, roles));
    }
}

// ── Logout ───────────────────────────────────────────────────────
public record LogoutCommand(string TokenHash) : IRequest<ApiResponse>;
public class LogoutHandler(IUnitOfWork uow) : IRequestHandler<LogoutCommand, ApiResponse>
{
    public async Task<ApiResponse> Handle(LogoutCommand cmd, CancellationToken ct) {
        await uow.Users.RevokeSessionAsync(cmd.TokenHash, ct);
        await uow.SaveChangesAsync(ct);
        return ApiResponse.Ok("Cikis yapildi.");
    }
}

// ── Me ───────────────────────────────────────────────────────────
public record MeQuery(Guid UserId) : IRequest<ApiResponse<MeDto>>;
public record MeDto(Guid Id, string Email, string DisplayName, string? AvatarUrl, bool IsVerified, IEnumerable<string> Roles, DateTime? LastLoginAt);
public class MeHandler(IUnitOfWork uow) : IRequestHandler<MeQuery, ApiResponse<MeDto>>
{
    public async Task<ApiResponse<MeDto>> Handle(MeQuery q, CancellationToken ct) {
        var user = await uow.Users.GetWithRolesAsync(q.UserId, ct) ?? throw new NotFoundException("User", q.UserId);
        var roles = user.UserRoles.Select(ur => ur.Role.Name);
        return ApiResponse<MeDto>.Ok(new(user.Id, user.Email, user.DisplayName, user.AvatarUrl, user.EmailVerifiedAt.HasValue, roles, user.LastLoginAt));
    }
}
