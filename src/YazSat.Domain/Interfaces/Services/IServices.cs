using YazSat.Domain.Entities.Core;
namespace YazSat.Domain.Interfaces.Services;

public interface IAuthService
{
    string HashPassword(string password);
    bool VerifyPassword(string password, string hash);
    TokenPair GenerateTokens(User user, IEnumerable<string> roles);
    string HashToken(string token);
    Guid? ValidateAccessToken(string token);
}
public record TokenPair(string AccessToken, string RefreshToken, DateTime ExpiresAt);

public interface IEmailService
{
    Task SendWelcomeAsync(string to, string displayName, CancellationToken ct = default);
    Task SendPasswordResetAsync(string to, string resetLink, CancellationToken ct = default);
    Task SendOrderConfirmationAsync(string to, string orderNumber, decimal amount, CancellationToken ct = default);
    Task SendTicketCreatedAsync(string to, string ticketNumber, string subject, CancellationToken ct = default);
    Task SendProductApprovedAsync(string to, string productTitle, CancellationToken ct = default);
    Task SendProductRejectedAsync(string to, string productTitle, string reason, CancellationToken ct = default);
}

public interface IPaymentService
{
    Task<PaymentResult> CreatePaymentAsync(PaymentRequest request, CancellationToken ct = default);
    Task<RefundResult> RefundAsync(string providerRef, decimal amount, string reason, CancellationToken ct = default);
    bool VerifyWebhookSignature(string payload, string signature);
}
public record PaymentRequest(Guid OrderId, string OrderNumber, decimal Amount, string Currency, string CustomerEmail, string CustomerName, string? CardToken = null);
public record PaymentResult(bool Success, string? ProviderRef, string? ErrorCode, string? ErrorMessage);
public record RefundResult(bool Success, string? ErrorMessage);

public interface IStorageService
{
    Task<string> UploadAsync(Stream stream, string fileName, string contentType, CancellationToken ct = default);
    Task DeleteAsync(string url, CancellationToken ct = default);
}

public interface ICurrentUserService
{
    Guid? UserId { get; }
    string? Email { get; }
    IEnumerable<string> Roles { get; }
    bool IsAuthenticated { get; }
    bool IsInRole(string role);
    string? IpAddress { get; }
}

public interface ISlugService
{
    string Generate(string input);
    Task<string> GenerateUniqueAsync(string input, Func<string, Task<bool>> existsCheck);
}
