using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using YazSat.Application.Features.Auth;
using YazSat.Domain.Interfaces.Services;

namespace YazSat.API.Controllers.V1;

[ApiController]
[Route("api/v1/[controller]")]
public class AuthController(IMediator mediator, ICurrentUserService currentUser) : ControllerBase
{
    /// <summary>Kullanıcı girişi — JWT + Refresh token döner</summary>
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest req, CancellationToken ct)
    {
        var result = await mediator.Send(new LoginCommand(
            req.Email, req.Password,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            Request.Headers.UserAgent.ToString()), ct);

        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>Yeni kullanıcı kaydı</summary>
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest req, CancellationToken ct)
    {
        var result = await mediator.Send(
            new RegisterCommand(req.Email, req.Password, req.DisplayName), ct);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>Access token yenile</summary>
    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh([FromBody] RefreshRequest req, CancellationToken ct)
    {
        var result = await mediator.Send(new RefreshTokenCommand(
            req.RefreshToken,
            HttpContext.Connection.RemoteIpAddress?.ToString()), ct);
        return result.Success ? Ok(result) : Unauthorized(result);
    }

    /// <summary>Çıkış — session revoke</summary>
    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        var token  = Request.Headers.Authorization.ToString().Replace("Bearer ", "");
        var result = await mediator.Send(new LogoutCommand(token), ct);
        return Ok(result);
    }

    /// <summary>Mevcut kullanıcı profili</summary>
    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> Me(CancellationToken ct)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedAccessException();
        var result = await mediator.Send(new GetMeQuery(userId), ct);
        return Ok(result);
    }
}

// Request DTOs (sadece API katmanında)
public record LoginRequest(string Email, string Password);
public record RegisterRequest(string Email, string Password, string DisplayName);
public record RefreshRequest(string RefreshToken);
