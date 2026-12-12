using FluentValidation;
using MediatR;
using YazSat.Application.Features.Auth;
using YazSat.Domain.Exceptions;
using YazSat.Domain.Interfaces.Repositories;
using YazSat.Domain.Interfaces.Services;

namespace YazSat.Application.Features.Auth;

// ── Login ─────────────────────────────────────────────────────────
public record LoginCommand(string Email, string Password, string? IpAddress, string? UserAgent) : IRequest<AuthTokenDto>;

public class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().WithMessage("Gecerli bir e-posta giriniz.");
        RuleFor(x => x.Password).NotEmpty().MinimumLength(6);
    }
}

public class LoginCommandHandler(
    IUnitOfWork uow,
    IPasswordHasher hasher,
    IJwtService jwt) : IRequestHandler<LoginCommand, AuthTokenDto>
{
    public async Task<AuthTokenDto> Handle(LoginCommand cmd, CancellationToken ct)
    {
        var user = await uow.Users.GetByEmailAsync(cmd.Email, ct)
            ?? throw new NotFoundException("Kullanici", cmd.Email);

        if (!user.IsActive) throw new UnauthorizedException("Hesap pasif durumda.");
        if (user.IsLocked)  throw new UnauthorizedException("Hesap kilitli. Lutfen bekleyiniz.");

        if (!hasher.Verify(cmd.Password, user.PasswordHash))
        {
            user.RecordFailedLogin();
            uow.Users.Update(user);
            await uow.SaveChangesAsync(ct);
            throw new UnauthorizedException("E-posta veya sifre hatali.");
        }

        var userWithRoles = await uow.Users.GetWithRolesAsync(user.Id, ct) ?? user;
        var roles = userWithRoles.GetRoleNames().ToList();

        user.RecordLogin();
        uow.Users.Update(user);

        var accessToken  = jwt.GenerateAccessToken(user, roles);
        var refreshToken = jwt.GenerateRefreshToken();
        var expiresAt    = DateTime.UtcNow.AddHours(24);

        var session = Domain.Entities.Core.Session.Create(
            user.Id, jwt.HashToken(accessToken), jwt.HashToken(refreshToken),
            expiresAt, cmd.IpAddress, cmd.UserAgent);

        await uow.Users.AddSessionAsync(session, ct);
        await uow.SaveChangesAsync(ct);

        return new AuthTokenDto(accessToken, refreshToken, expiresAt, user.Id, user.Email, user.DisplayName, roles);
    }
}

// ── Register ──────────────────────────────────────────────────────
public record RegisterCommand(string Email, string Password, string DisplayName) : IRequest<AuthTokenDto>;

public class RegisterCommandValidator : AbstractValidator<RegisterCommand>
{
    public RegisterCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8)
            .Matches("[A-Z]").WithMessage("En az bir buyuk harf gerekli.")
            .Matches("[0-9]").WithMessage("En az bir rakam gerekli.");
        RuleFor(x => x.DisplayName).NotEmpty().MinimumLength(2).MaximumLength(100);
    }
}

public class RegisterCommandHandler(
    IUnitOfWork uow,
    IPasswordHasher hasher,
    IJwtService jwt,
    IEmailService email) : IRequestHandler<RegisterCommand, AuthTokenDto>
{
    public async Task<AuthTokenDto> Handle(RegisterCommand cmd, CancellationToken ct)
    {
        if (await uow.Users.EmailExistsAsync(cmd.Email, ct))
            throw new ConflictException("Bu e-posta adresi zaten kayitli.");

        var hash = hasher.Hash(cmd.Password);
        var user = Domain.Entities.Core.User.Create(cmd.Email, hash, cmd.DisplayName);
        await uow.Users.AddAsync(user, ct);

        // Default customer role
        var customerRole = await uow.Users.GetRoleByNameAsync("customer", ct);
        if (customerRole != null)
        {
            var ur = Domain.Entities.Core.UserRole.Create(user.Id, customerRole.Id);
            await uow.Users.AddAsync(ur, ct);
        }

        await uow.SaveChangesAsync(ct);

        var roles = new[] { "customer" };
        var accessToken  = jwt.GenerateAccessToken(user, roles);
        var refreshToken = jwt.GenerateRefreshToken();
        var expiresAt    = DateTime.UtcNow.AddHours(24);

        var session = Domain.Entities.Core.Session.Create(user.Id, jwt.HashToken(accessToken), jwt.HashToken(refreshToken), expiresAt);
        await uow.Users.AddSessionAsync(session, ct);
        await uow.SaveChangesAsync(ct);

        await email.SendWelcomeAsync(user.Email, user.DisplayName, ct);

        return new AuthTokenDto(accessToken, refreshToken, expiresAt, user.Id, user.Email, user.DisplayName, roles);
    }
}

// ── Logout ────────────────────────────────────────────────────────
public record LogoutCommand(string TokenHash) : IRequest;

public class LogoutCommandHandler(IUnitOfWork uow) : IRequestHandler<LogoutCommand>
{
    public async Task Handle(LogoutCommand cmd, CancellationToken ct)
    {
        var session = await uow.Users.GetSessionByTokenHashAsync(cmd.TokenHash, ct);
        if (session is null) return;
        session.Revoke();
        uow.Users.Update(session);
        await uow.SaveChangesAsync(ct);
    }
}
