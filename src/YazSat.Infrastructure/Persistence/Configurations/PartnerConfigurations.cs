using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using YazSat.Domain.Entities.Partner;
using YazSat.Domain.Enums;
using YazSat.Infrastructure.Persistence.Configurations;

namespace YazSat.Infrastructure.Persistence.Configurations;

public class SellerProfileConfiguration : IEntityTypeConfiguration<SellerProfile>
{
    public void Configure(EntityTypeBuilder<SellerProfile> b)
    {
        b.ToTable("seller_profiles", "partner");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.CompanyName).HasMaxLength(200);
        b.Property(x => x.TaxNumber).HasMaxLength(11);
        b.Property(x => x.TotalSales).HasColumnType("numeric(14,2)");
        b.Property(x => x.TotalCommission).HasColumnType("numeric(14,2)");
        b.Property(x => x.CommissionTier)
            .HasConversion(v => v.ToString().ToSnakeCase(), v => Enum.Parse<CommissionTier>(v, true))
            .HasMaxLength(20);
        b.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => x.UserId).IsUnique().HasDatabaseName("uq_sp_user");
        b.HasQueryFilter(x => x.DeletedAt == null);
    }
}

public class PortfolioItemConfiguration : IEntityTypeConfiguration<PortfolioItem>
{
    public void Configure(EntityTypeBuilder<PortfolioItem> b)
    {
        b.ToTable("portfolio_items", "partner");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.CommissionRate).HasColumnType("numeric(5,2)");
        b.Property(x => x.CustomPrice).HasColumnType("numeric(12,2)");
        b.Property(x => x.Status)
            .HasConversion(v => v.ToString().ToSnakeCase(), v => Enum.Parse<PortfolioStatus>(v, true))
            .HasMaxLength(20);
        b.HasOne(x => x.Seller).WithMany(s => s.PortfolioItems).HasForeignKey(x => x.SellerId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.SellerId, x.ProductId }).IsUnique().HasFilter("deleted_at IS NULL").HasDatabaseName("uq_portfolio_unique");
        b.HasQueryFilter(x => x.DeletedAt == null);
    }
}

public class CommissionLedgerConfiguration : IEntityTypeConfiguration<CommissionLedger>
{
    public void Configure(EntityTypeBuilder<CommissionLedger> b)
    {
        b.ToTable("commission_ledger", "partner");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Amount).HasColumnType("numeric(12,2)");
        b.Property(x => x.BalanceAfter).HasColumnType("numeric(14,2)");
        b.Property(x => x.Description).HasMaxLength(300).IsRequired();
        b.Property(x => x.EntryType)
            .HasConversion(v => v.ToString().ToSnakeCase(), v => Enum.Parse<EntryType>(v, true))
            .HasMaxLength(30);
        b.HasOne(x => x.Order).WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Seller).WithMany(s => s.LedgerEntries).HasForeignKey(x => x.SellerId).OnDelete(DeleteBehavior.Restrict);
    }
}
