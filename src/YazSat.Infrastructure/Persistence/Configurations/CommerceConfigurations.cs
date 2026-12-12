using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using YazSat.Domain.Entities.Commerce;
using YazSat.Domain.Enums;
using YazSat.Infrastructure.Persistence.Configurations;

namespace YazSat.Infrastructure.Persistence.Configurations;

public class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> b)
    {
        b.ToTable("orders", "commerce");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.OrderNumber).HasMaxLength(20).HasDefaultValue("").IsRequired();
        b.Property(x => x.TotalAmount).HasColumnType("numeric(12,2)");
        b.Property(x => x.PlatformFee).HasColumnType("numeric(12,2)");
        b.Property(x => x.SellerCommission).HasColumnType("numeric(12,2)");
        b.Property(x => x.DeveloperAmount).HasColumnType("numeric(12,2)");
        b.Property(x => x.TaxAmount).HasColumnType("numeric(12,2)");
        b.Property(x => x.Currency).HasMaxLength(3).HasDefaultValue("TRY");
        b.Property(x => x.PaymentProvider).HasMaxLength(30).HasDefaultValue("iyzico");
        b.Property(x => x.ProviderRef).HasMaxLength(200);
        b.Property(x => x.Metadata).HasColumnType("jsonb").HasDefaultValueSql("'{}'");
        b.Property(x => x.Status)
            .HasConversion(v => v.ToString().ToSnakeCase(), v => Enum.Parse<OrderStatus>(v, true))
            .HasMaxLength(30);
        b.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Seller).WithMany().HasForeignKey(x => x.SellerId).OnDelete(DeleteBehavior.SetNull);
        b.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => x.OrderNumber).IsUnique().HasDatabaseName("uq_orders_num");
        b.HasIndex(x => x.Status).HasFilter("deleted_at IS NULL").HasDatabaseName("idx_orders_status");
        b.HasQueryFilter(x => x.DeletedAt == null);
    }
}

public class InvoiceConfiguration : IEntityTypeConfiguration<Invoice>
{
    public void Configure(EntityTypeBuilder<Invoice> b)
    {
        b.ToTable("invoices", "commerce");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.InvoiceNumber).HasMaxLength(30).IsRequired();
        b.Property(x => x.Subtotal).HasColumnType("numeric(12,2)");
        b.Property(x => x.TaxAmount).HasColumnType("numeric(12,2)");
        b.Property(x => x.Total).HasColumnType("numeric(12,2)");
        b.Property(x => x.TaxRate).HasColumnType("numeric(5,2)");
        b.Property(x => x.IssuerVkn).HasMaxLength(11).IsRequired();
        b.Property(x => x.ReceiverName).HasMaxLength(200).IsRequired();
        b.Property(x => x.InvoiceType)
            .HasConversion(v => v == InvoiceType.EArsiv ? "e_arsiv" : "e_fatura", v => v == "e_arsiv" ? InvoiceType.EArsiv : InvoiceType.EFatura)
            .HasMaxLength(20);
        b.Property(x => x.GibStatus)
            .HasConversion(v => v.ToString().ToSnakeCase(), v => Enum.Parse<GibStatus>(v, true))
            .HasMaxLength(30);
        b.HasOne(x => x.Order).WithMany(o => o.Invoices).HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
        b.HasQueryFilter(x => x.DeletedAt == null);
    }
}

public class RefundConfiguration : IEntityTypeConfiguration<Refund>
{
    public void Configure(EntityTypeBuilder<Refund> b)
    {
        b.ToTable("refunds", "commerce");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Amount).HasColumnType("numeric(12,2)");
        b.Property(x => x.Status)
            .HasConversion(v => v.ToString().ToSnakeCase(), v => Enum.Parse<RefundStatus>(v, true))
            .HasMaxLength(20);
        b.HasOne(x => x.Order).WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
        b.HasQueryFilter(x => x.DeletedAt == null);
    }
}
