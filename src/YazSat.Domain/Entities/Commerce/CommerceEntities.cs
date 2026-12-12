using YazSat.Domain.Common;
using YazSat.Domain.Entities.Catalog;
using YazSat.Domain.Entities.Core;
using YazSat.Domain.Enums;
using YazSat.Domain.Events;
using YazSat.Domain.Exceptions;
namespace YazSat.Domain.Entities.Commerce;

public class Order : BaseEntity
{
    public string OrderNumber { get; private set; } = "";
    public Guid CustomerId { get; private set; }
    public Guid? SellerId { get; private set; }
    public Guid ProductId { get; private set; }
    public Guid? SupportPlanId { get; private set; }
    public OrderStatus Status { get; private set; } = OrderStatus.Pending;
    public decimal TotalAmount { get; private set; }
    public decimal PlatformFee { get; private set; }
    public decimal SellerCommission { get; private set; }
    public decimal DeveloperAmount { get; private set; }
    public decimal TaxAmount { get; private set; }
    public string Currency { get; private set; } = "TRY";
    public string PaymentProvider { get; private set; } = "iyzico";
    public string? ProviderRef { get; private set; }
    public DateTime? PaidAt { get; private set; }
    public string? Notes { get; private set; }
    public string Metadata { get; private set; } = "{}";
    public User Customer { get; private set; } = default!;
    public User? Seller { get; private set; }
    public Product Product { get; private set; } = default!;
    public SupportPlan? SupportPlan { get; private set; }
    public ICollection<Invoice> Invoices { get; private set; } = [];
    private Order() { }
    public static Order Create(Guid customerId, Guid productId, decimal totalAmount, decimal platformFeeRate = 0.15m, decimal taxRate = 0.20m, Guid? sellerId = null, Guid? supportPlanId = null, decimal sellerRate = 0.05m)
    {
        if (totalAmount <= 0) throw new BusinessRuleException("Siparis tutari sifirdan buyuk olmali.");
        var fee = Math.Round(totalAmount * platformFeeRate, 2);
        var tax = Math.Round(totalAmount * taxRate, 2);
        var sel = sellerId.HasValue ? Math.Round(totalAmount * sellerRate, 2) : 0;
        var dev = totalAmount - fee - sel;
        var o = new Order { CustomerId = customerId, ProductId = productId, SellerId = sellerId, SupportPlanId = supportPlanId, TotalAmount = totalAmount, PlatformFee = fee, SellerCommission = sel, DeveloperAmount = dev, TaxAmount = tax };
        o.AddDomainEvent(new OrderCreatedEvent(o.Id, customerId, productId, totalAmount));
        return o;
    }
    public void MarkAsPaid(string providerRef, string? metadata = null) {
        if (Status != OrderStatus.Pending && Status != OrderStatus.Processing)
            throw new InvalidStatusTransitionException("Order", Status.ToString(), "Paid");
        Status = OrderStatus.Paid; ProviderRef = providerRef; PaidAt = DateTime.UtcNow;
        if (metadata is not null) Metadata = metadata;
        AddDomainEvent(new OrderPaidEvent(Id, providerRef));
    }
    public void MarkAsFailed() => Status = OrderStatus.Failed;
    public void Refund(decimal amount, string reason) {
        if (Status != OrderStatus.Paid) throw new BusinessRuleException("Sadece odenmis siparisler iade edilebilir.");
        if (amount > TotalAmount) throw new BusinessRuleException("Iade tutari siparis tutarini amamaz.");
        Status = OrderStatus.Refunded;
        AddDomainEvent(new OrderRefundedEvent(Id, amount, reason));
    }
}

public class Invoice : BaseEntity
{
    public string InvoiceNumber { get; private set; } = default!;
    public InvoiceType InvoiceType { get; private set; } = InvoiceType.EArsiv;
    public Guid OrderId { get; private set; }
    public string IssuerVkn { get; private set; } = default!;
    public string? ReceiverVkn { get; private set; }
    public string ReceiverName { get; private set; } = default!;
    public decimal Subtotal { get; private set; }
    public decimal TaxRate { get; private set; } = 20;
    public decimal TaxAmount { get; private set; }
    public decimal Total { get; private set; }
    public Guid? GibUuid { get; private set; }
    public GibStatus GibStatus { get; private set; } = GibStatus.Pending;
    public DateTime IssuedAt { get; private set; } = DateTime.UtcNow;
    public string? PdfUrl { get; private set; }
    public string? XmlUrl { get; private set; }
    public Order Order { get; private set; } = default!;
    private Invoice() { }
    public static Invoice Create(string invoiceNumber, Guid orderId, string issuerVkn, string receiverName, decimal subtotal, decimal taxRate = 20) =>
        new() { InvoiceNumber = invoiceNumber, OrderId = orderId, IssuerVkn = issuerVkn, ReceiverName = receiverName, Subtotal = subtotal, TaxRate = taxRate, TaxAmount = Math.Round(subtotal * taxRate / 100, 2), Total = Math.Round(subtotal * (1 + taxRate / 100), 2) };
}

public class Refund : BaseEntity
{
    public Guid OrderId { get; private set; }
    public decimal Amount { get; private set; }
    public string Reason { get; private set; } = default!;
    public RefundStatus Status { get; private set; } = RefundStatus.Pending;
    public string? ProviderRef { get; private set; }
    public DateTime? ProcessedAt { get; private set; }
    public Guid? ProcessedBy { get; private set; }
    public Order Order { get; private set; } = default!;
    private Refund() { }
    public static Refund Create(Guid orderId, decimal amount, string reason) => new() { OrderId = orderId, Amount = amount, Reason = reason };
    public void Complete(Guid by, string? pRef = null) { Status = RefundStatus.Completed; ProcessedAt = DateTime.UtcNow; ProcessedBy = by; ProviderRef = pRef; }
}
