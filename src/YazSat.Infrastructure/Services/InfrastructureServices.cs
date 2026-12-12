using System.Text;
using System.Text.RegularExpressions;
using MailKit.Net.Smtp;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MimeKit;
using YazSat.Domain.Interfaces.Services;
using System.Security.Claims;

namespace YazSat.Infrastructure.Services.Email;

public class MailKitEmailService(IConfiguration config, ILogger<MailKitEmailService> logger)
    : IEmailService
{
    public async Task SendAsync(EmailMessage message, CancellationToken ct = default)
    {
        var host     = config["Email:Host"]     ?? "smtp.gmail.com";
        var port     = int.Parse(config["Email:Port"] ?? "587");
        var user     = config["Email:Username"] ?? "";
        var pass     = config["Email:Password"] ?? "";
        var fromName = config["Email:FromName"] ?? "YazSat";
        var fromAddr = config["Email:FromAddress"] ?? user;

        var mime = new MimeMessage();
        mime.From.Add(new MailboxAddress(fromName, fromAddr));
        mime.To.Add(MailboxAddress.Parse(message.To));
        mime.Subject = message.Subject;

        var body = new BodyBuilder
        {
            HtmlBody  = message.HtmlBody,
            TextBody  = message.PlainBody ?? StripHtml(message.HtmlBody),
        };
        mime.Body = body.ToMessageBody();

        try
        {
            using var client = new SmtpClient();
            await client.ConnectAsync(host, port, MailKit.Security.SecureSocketOptions.StartTls, ct);
            await client.AuthenticateAsync(user, pass, ct);
            await client.SendAsync(mime, ct);
            await client.DisconnectAsync(true, ct);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "E-posta gönderilemedi: {To}", message.To);
            throw;
        }
    }

    public Task SendTemplateAsync(string templateName, string to, object variables, CancellationToken ct = default)
    {
        // Basit template sistemi — production'da SendGrid/Postmark kullanılır
        var subject = templateName switch
        {
            "welcome"          => "YazSat'a Hoş Geldiniz!",
            "order_confirmed"  => "Siparişiniz Onaylandı",
            "ticket_created"   => "Destek Talebiniz Alındı",
            "product_approved" => "Ürününüz Onaylandı",
            _                  => "YazSat Bildirimi",
        };
        var html = $"<p>{templateName} template — değişkenler: {System.Text.Json.JsonSerializer.Serialize(variables)}</p>";
        return SendAsync(new EmailMessage(to, subject, html), ct);
    }

    private static string StripHtml(string html) =>
        Regex.Replace(html, "<[^>]+>", "").Trim();
}

namespace YazSat.Infrastructure.Services;

public class SlugService : ISlugService
{
    private static readonly Dictionary<char, string> TrMap = new()
    {
        {'ş','s'},{'Ş','s'},{'ı','i'},{'İ','i'},{'ğ','g'},{'Ğ','g'},
        {'ü','u'},{'Ü','u'},{'ö','o'},{'Ö','o'},{'ç','c'},{'Ç','c'},
    };

    public string Generate(string input)
    {
        var sb = new StringBuilder();
        foreach (var c in input)
            sb.Append(TrMap.TryGetValue(c, out var r) ? r : c);

        return Regex.Replace(
            sb.ToString().ToLowerInvariant().Trim(),
            @"[^a-z0-9\-]", "-")
            .Trim('-');
    }

    public async Task<string> GenerateUniqueAsync(string input, Func<string, Task<bool>> existsCheck)
    {
        var slug = Generate(input);
        if (!await existsCheck(slug)) return slug;

        for (var i = 2; i <= 100; i++)
        {
            var candidate = $"{slug}-{i}";
            if (!await existsCheck(candidate)) return candidate;
        }
        return $"{slug}-{Guid.NewGuid():N}";
    }
}

public class CurrentUserService(IHttpContextAccessor accessor) : ICurrentUserService
{
    private ClaimsPrincipal? User => accessor.HttpContext?.User;

    public Guid? UserId => Guid.TryParse(
        User?.FindFirstValue(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub),
        out var id) ? id : null;

    public string? Email => User?.FindFirstValue(
        System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Email);

    public IEnumerable<string> Roles =>
        User?.FindAll(ClaimTypes.Role).Select(c => c.Value) ?? [];

    public string? IpAddress =>
        accessor.HttpContext?.Connection.RemoteIpAddress?.ToString();

    public bool IsAuthenticated => User?.Identity?.IsAuthenticated ?? false;
}
