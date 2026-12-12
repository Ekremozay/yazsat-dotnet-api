using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using YazSat.Domain.Interfaces.Services;

namespace YazSat.Infrastructure.Services.Payment;

/// <summary>
/// iyzico entegrasyonu stub implementasyonu.
/// Gercek entegrasyon icin: https://dev.iyzipay.com
/// PM: dotnet add package Iyzipay
/// </summary>
public class IyzicoPaymentService(IConfiguration config, ILogger<IyzicoPaymentService> logger) : IPaymentService
{
    private readonly string _apiKey    = config["Iyzico:ApiKey"] ?? "";
    private readonly string _secretKey = config["Iyzico:SecretKey"] ?? "";
    private readonly string _baseUrl   = config["Iyzico:BaseUrl"] ?? "https://sandbox-api.iyzipay.com";

    public async Task<PaymentResult> CreatePaymentAsync(PaymentRequest request, CancellationToken ct = default)
    {
        await Task.Delay(100, ct); // Simulated network call
        logger.LogInformation("Payment created for Order {OrderId}, Amount: {Amount}", request.OrderId, request.Amount);
        // TODO: Gercek iyzico SDK entegrasyonu
        return new PaymentResult(true, $"iyzico-{Guid.NewGuid():N}", null);
    }

    public async Task<RefundResult> RefundAsync(string providerRef, decimal amount, string reason, CancellationToken ct = default)
    {
        await Task.Delay(100, ct);
        logger.LogInformation("Refund for {ProviderRef}, Amount: {Amount}", providerRef, amount);
        return new RefundResult(true, $"refund-{Guid.NewGuid():N}", null);
    }
}
