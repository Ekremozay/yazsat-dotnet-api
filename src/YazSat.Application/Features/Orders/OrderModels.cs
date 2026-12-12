using YazSat.Domain.Enums;

namespace YazSat.Application.Features.Orders;

public record OrderDto(
    Guid Id, string OrderNumber, OrderStatus Status,
    decimal TotalAmount, decimal PlatformFee,
    decimal DeveloperAmount, decimal SellerCommission, decimal TaxAmount,
    string Currency, string PaymentProvider, string? ProviderRef,
    DateTime? PaidAt, DateTime CreatedAt,
    string CustomerEmail, string CustomerName,
    string ProductTitle, string? SellerName);

public record CreateOrderRequest(Guid ProductId, Guid? SupportPlanId, Guid? SellerId, string CardToken);
