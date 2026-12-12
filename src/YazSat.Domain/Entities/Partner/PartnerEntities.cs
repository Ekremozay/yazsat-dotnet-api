using YazSat.Domain.Common;
using YazSat.Domain.Entities.Catalog;
using YazSat.Domain.Entities.Commerce;
using YazSat.Domain.Entities.Core;
using YazSat.Domain.Enums;
using YazSat.Domain.Exceptions;
namespace YazSat.Domain.Entities.Partner;

public class SellerProfile : BaseEntity
{
    public Guid UserId { get; private set; }
    public string? CompanyName { get; private set; }
    public string? TaxNumber { get; private set; }
    public string? Bio { get; private set; }
    public string? Website { get; private set; }
    public DateTime? VerifiedAt { get; private set; }
    public Guid? VerifiedBy { get; private set; }
    public CommissionTier CommissionTier { get; private set; } = CommissionTier.Standard;
    public decimal TotalSales { get; private set; }
    public decimal TotalCommission { get; private set; }
    public string? Iban { get; private set; }
    public int PayoutDay { get; private set; } = 15;
    public User User { get; private set; } = default!;
    public ICollection<PortfolioItem> PortfolioItems { get; private set; } = [];
    public ICollection<CommissionLedger> LedgerEntries { get; private set; } = [];
    private SellerProfile() { }
    public static SellerProfile Create(Guid userId, string? companyName = null) => new() { UserId = userId, CompanyName = companyName?.Trim() };
    public void Verify(Guid by) { VerifiedAt = DateTime.UtcNow; VerifiedBy = by; }
    public void UpdateTier(CommissionTier t) => CommissionTier = t;
    public decimal GetCommissionRate() => CommissionTier switch { CommissionTier.Silver => 0.07m, CommissionTier.Gold => 0.09m, CommissionTier.Platinum => 0.12m, _ => 0.05m };
}

public class PortfolioItem : BaseEntity
{
    public Guid SellerId { get; private set; }
    public Guid ProductId { get; private set; }
    public decimal CommissionRate { get; private set; }
    public decimal? CustomPrice { get; private set; }
    public PortfolioStatus Status { get; private set; } = PortfolioStatus.Pending;
    public DateTime? ApprovedAt { get; private set; }
    public Guid? ApprovedBy { get; private set; }
    public int SalesCount { get; private set; }
    public SellerProfile Seller { get; private set; } = default!;
    public Product Product { get; private set; } = default!;
    private PortfolioItem() { }
    public static PortfolioItem Create(Guid sellerId, Guid productId, decimal commissionRate) =>
        new() { SellerId = sellerId, ProductId = productId, CommissionRate = commissionRate };
    public void Approve(Guid by) { Status = PortfolioStatus.Active; ApprovedAt = DateTime.UtcNow; ApprovedBy = by; }
    public void IncrementSales() => SalesCount++;
}

public class CommissionLedger : BaseEntity
{
    public Guid OrderId { get; private set; }
    public Guid SellerId { get; private set; }
    public EntryType EntryType { get; private set; }
    public decimal Amount { get; private set; }
    public decimal BalanceAfter { get; private set; }
    public string Description { get; private set; } = default!;
    public Guid? ReferenceId { get; private set; }
    public DateTime ProcessedAt { get; private set; } = DateTime.UtcNow;
    public Order Order { get; private set; } = default!;
    public SellerProfile Seller { get; private set; } = default!;
    private CommissionLedger() { }
    public static CommissionLedger Create(Guid orderId, Guid sellerId, EntryType type, decimal amount, decimal balanceAfter, string description) =>
        new() { OrderId = orderId, SellerId = sellerId, EntryType = type, Amount = amount, BalanceAfter = balanceAfter, Description = description };
}
