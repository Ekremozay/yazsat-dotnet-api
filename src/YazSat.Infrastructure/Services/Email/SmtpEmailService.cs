using MailKit.Net.Smtp;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MimeKit;
using YazSat.Domain.Interfaces.Services;

namespace YazSat.Infrastructure.Services.Email;

public class SmtpEmailService(IConfiguration config, ILogger<SmtpEmailService> logger) : IEmailService
{
    private readonly string _host     = config["Email:Host"]     ?? "localhost";
    private readonly int    _port     = int.Parse(config["Email:Port"] ?? "587");
    private readonly string _username = config["Email:Username"] ?? "";
    private readonly string _password = config["Email:Password"] ?? "";
    private readonly string _from     = config["Email:From"]     ?? "noreply@yazsat.com";
    private readonly string _fromName = config["Email:FromName"] ?? "YazSat";

    public async Task SendWelcomeAsync(string toEmail, string displayName, CancellationToken ct = default) =>
        await SendAsync(toEmail, "YazSat'e Hosgeldiniz!", $"Merhaba {displayName}, hesabiniz olusturuldu.", ct);

    public async Task SendPasswordResetAsync(string toEmail, string resetLink, CancellationToken ct = default) =>
        await SendAsync(toEmail, "Sifre Sifirlama", $"Sifrenizi sifirlamak icin tiklayin: {resetLink}", ct);

    public async Task SendOrderConfirmationAsync(string toEmail, string orderNumber, decimal amount, CancellationToken ct = default) =>
        await SendAsync(toEmail, $"Siparis Onaylandi - {orderNumber}", $"Siparisiniiz onaylandi. Tutar: {amount:C}", ct);

    public async Task SendTicketCreatedAsync(string toEmail, string ticketNumber, string subject, CancellationToken ct = default) =>
        await SendAsync(toEmail, $"Ticket Olusturuldu - {ticketNumber}", $"Konunuz: {subject}", ct);

    public async Task SendProductApprovedAsync(string toEmail, string productTitle, CancellationToken ct = default) =>
        await SendAsync(toEmail, "Urunuz Onaylandi", $"{productTitle} urununuz onaylandi.", ct);

    public async Task SendProductRejectedAsync(string toEmail, string productTitle, string reason, CancellationToken ct = default) =>
        await SendAsync(toEmail, "Urunuz Reddedildi", $"{productTitle} reddedildi. Sebep: {reason}", ct);

    private async Task SendAsync(string to, string subject, string body, CancellationToken ct)
    {
        try
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(_fromName, _from));
            message.To.Add(MailboxAddress.Parse(to));
            message.Subject = subject;
            message.Body = new TextPart("plain") { Text = body };

            using var client = new SmtpClient();
            await client.ConnectAsync(_host, _port, MailKit.Security.SecureSocketOptions.StartTlsWhenAvailable, ct);
            if (!string.IsNullOrEmpty(_username)) await client.AuthenticateAsync(_username, _password, ct);
            await client.SendAsync(message, ct);
            await client.DisconnectAsync(true, ct);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Email gonderilemedi: {To} - {Subject}", to, subject);
        }
    }
}
