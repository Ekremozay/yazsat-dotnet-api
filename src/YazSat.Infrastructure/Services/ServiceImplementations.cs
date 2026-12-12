using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using YazSat.Domain.Interfaces.Services;
using YazSat.Infrastructure.Options;

namespace YazSat.Infrastructure.Services;

// ── JWT Token Service ─────────────────────────────────────────────
public class JwtTokenService(IOptions<JwtOptions> opts) : ITokenService
{
    private readonly JwtOptions _opts = opts.Value;

    public string GenerateAccessToken(Guid userId, string email, IEnumerable<string> roles)
    {
        var key  = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_opts.Secret));
        var creds= new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new(JwtRegisteredClaimNames.Email, email),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
        };
        claims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));

        var token = new JwtSecurityToken(
            issuer:   _opts.Issuer,
            audience: _opts.Audience,
            claims:   claims,
            expires:  DateTime.UtcNow.AddMinutes(_opts.ExpirationMinutes),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public string GenerateRefreshToken() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));

    public string HashToken(string token)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(token));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    public (Guid userId, string email, IEnumerable<string> roles)? ValidateAccessToken(string token)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_opts.Secret));
        var handler = new JwtSecurityTokenHandler();
        try
        {
            var principal = handler.ValidateToken(token, new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey         = key,
                ValidateIssuer           = true,
                ValidIssuer              = _opts.Issuer,
                ValidateAudience         = true,
                ValidAudience            = _opts.Audience,
                ValidateLifetime         = true,
                ClockSkew                = TimeSpan.Zero,
            }, out _);

            var userId = Guid.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var email  = principal.FindFirstValue(ClaimTypes.Email)!;
            var roles  = principal.FindAll(ClaimTypes.Role).Select(c => c.Value);
            return (userId, email, roles);
        }
        catch { return null; }
    }
}

// ── Password Service ──────────────────────────────────────────────
public class BcryptPasswordService : IPasswordService
{
    public string Hash(string plainText)   => BCrypt.Net.BCrypt.HashPassword(plainText, workFactor: 12);
    public bool Verify(string plain, string hash) => BCrypt.Net.BCrypt.Verify(plain, hash);
}

// ── Slug Service ──────────────────────────────────────────────────
public partial class SlugService : ISlugService
{
    [GeneratedRegex(@"[^a-z0-9\s-]")]     private static partial Regex NonAlphanumeric();
    [GeneratedRegex(@"\s+|-+")]            private static partial Regex Whitespace();

    private static readonly Dictionary<char, string> TurkishMap = new()
    {
        ['ç'] = "c", ['Ç'] = "c", ['ğ'] = "g", ['Ğ'] = "g",
        ['ı'] = "i", ['İ'] = "i", ['ö'] = "o", ['Ö'] = "o",
        ['ş'] = "s", ['Ş'] = "s", ['ü'] = "u", ['Ü'] = "u",
    };

    public string Generate(string input)
    {
        var sb = new StringBuilder(input.ToLowerInvariant());
        foreach (var (k, v) in TurkishMap) sb.Replace(k, v[0]);
        var slug = sb.ToString();
        slug = NonAlphanumeric().Replace(slug, " ");
        slug = Whitespace().Replace(slug.Trim(), "-");
        return slug[..Math.Min(slug.Length, 120)];
    }

    public async Task<string> GenerateUniqueAsync(string input, Func<string, Task<bool>> existsCheck)
    {
        var slug = Generate(input);
        var candidate = slug;
        var counter = 1;
        while (await existsCheck(candidate))
            candidate = $"{slug}-{counter++}";
        return candidate;
    }
}

// ── Current User Service ──────────────────────────────────────────
public class CurrentUserService(IHttpContextAccessor accessor) : ICurrentUserService
{
    private readonly ClaimsPrincipal? _principal = accessor.HttpContext?.User;

    public Guid? UserId
    {
        get
        {
            var id = _principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            return id is null ? null : Guid.TryParse(id, out var g) ? g : null;
        }
    }

    public string? Email => _principal?.FindFirstValue(ClaimTypes.Email);

    public IEnumerable<string> Roles =>
        _principal?.FindAll(ClaimTypes.Role).Select(c => c.Value) ?? [];

    public string? IpAddress =>
        accessor.HttpContext?.Connection.RemoteIpAddress?.ToString();

    public bool IsAuthenticated => _principal?.Identity?.IsAuthenticated == true;
}

// ── Email Service ─────────────────────────────────────────────────
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using YazSat.Infrastructure.Options;

namespace YazSat.Infrastructure.Services;

public class SmtpEmailService(IOptions<SmtpOptions> opts) : IEmailService
{
    private readonly SmtpOptions _opts = opts.Value;

    public async Task SendAsync(EmailMessage message, CancellationToken ct = default)
    {
        var mm = new MimeMessage();
        mm.From.Add(new MailboxAddress(_opts.FromName, _opts.FromAddress));
        mm.To.Add(MailboxAddress.Parse(message.To));
        mm.Subject = message.Subject;

        var builder = new BodyBuilder
        {
            HtmlBody  = message.HtmlBody,
            TextBody  = message.PlainBody ?? string.Empty,
        };
        mm.Body = builder.ToMessageBody();

        using var smtp = new SmtpClient();
        await smtp.ConnectAsync(_opts.Host, _opts.Port,
            _opts.UseSsl ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTlsWhenAvailable, ct);
        if (!string.IsNullOrEmpty(_opts.Username))
            await smtp.AuthenticateAsync(_opts.Username, _opts.Password, ct);
        await smtp.SendAsync(mm, ct);
        await smtp.DisconnectAsync(true, ct);
    }

    public Task SendTemplateAsync(string templateName, string to, object variables, CancellationToken ct)
    {
        // TODO: Handlebars/Scriban şablon motoru ile genişletilebilir
        throw new NotImplementedException("Template email henüz implemente edilmedi.");
    }
}

// ── iyzico Payment Service ────────────────────────────────────────
namespace YazSat.Infrastructure.Services;

public class IyzicoPaymentService : IPaymentService
{
    // TODO: iyzico .NET SDK veya HttpClient ile gerçek implementasyon
    public Task<PaymentResult> ChargeAsync(PaymentRequest request, CancellationToken ct)
    {
        // Şimdilik test ortamında başarılı dön
        return Task.FromResult(new PaymentResult(
            IsSuccess: true,
            ProviderRef: $"IYZ-TEST-{Guid.NewGuid():N}",
            ErrorMessage: null,
            RawResponse: "{}"));
    }

    public Task<PaymentResult> RefundAsync(string providerRef, decimal amount, CancellationToken ct) =>
        Task.FromResult(new PaymentResult(true, providerRef, null, "{}"));
}
