using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using YazSat.Domain.Entities.Catalog;
using YazSat.Domain.Entities.Commerce;
using YazSat.Domain.Entities.Core;
using YazSat.Domain.Entities.Partner;
using YazSat.Domain.Entities.Support;
using YazSat.Domain.Enums;

namespace YazSat.Infrastructure.Persistence.Configurations;

// ── core.users ────────────────────────────────────────────────────
public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> b)
    {
        b.ToTable("users", "core");
        b.HasKey(e => e.Id);
        b.Property(e => e.Email).HasMaxLength(255).IsRequired();
        b.Property(e => e.PasswordHash).HasMaxLength(255).IsRequired();
        b.Property(e => e.DisplayName).HasMaxLength(100).IsRequired();
        b.Property(e => e.AvatarUrl).HasMaxLength(500);
        b.Property(e => e.Phone).HasMaxLength(20);
        b.Property(e => e.Locale).HasMaxLength(10).HasDefaultValue("tr-TR");
        b.Property(e => e.Timezone).HasMaxLength(50).HasDefaultValue("Europe/Istanbul");
        b.Property(e => e.FailedLoginCount).HasDefaultValue(0);
        b.Property(e => e.RowVersion).HasDefaultValue(1).IsConcurrencyToken();
        b.HasIndex(e => e.Email).IsUnique().HasFilter("deleted_at IS NULL");
        b.HasMany(e => e.UserRoles).WithOne(ur => ur.User).HasForeignKey(ur => ur.UserId);
        b.HasMany(e => e.Sessions).WithOne(s => s.User).HasForeignKey(s => s.UserId);
    }
}

public class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> b)
    {
        b.ToTable("roles", "core");
        b.HasKey(e => e.Id);
        b.Property(e => e.Name).HasMaxLength(50).IsRequired();
        b.Property(e => e.Permissions).HasColumnType("jsonb").HasDefaultValue("[]");
        b.HasIndex(e => e.Name).IsUnique();
        b.HasMany(e => e.UserRoles).WithOne(ur => ur.Role).HasForeignKey(ur => ur.RoleId);
    }
}

public class UserRoleConfiguration : IEntityTypeConfiguration<UserRole>
{
    public void Configure(EntityTypeBuilder<UserRole> b)
    {
        b.ToTable("user_roles", "core");
        b.HasKey(e => e.Id);
        b.HasIndex(e => new { e.UserId, e.RoleId }).IsUnique();
    }
}

public class SessionConfiguration : IEntityTypeConfiguration<Session>
{
    public void Configure(EntityTypeBuilder<Session> b)
    {
        b.ToTable("sessions", "core");
        b.HasKey(e => e.Id);
        b.Property(e => e.TokenHash).HasMaxLength(255).IsRequired();
        b.Property(e => e.RefreshHash).HasMaxLength(255).IsRequired();
        b.Property(e => e.DeviceId).HasMaxLength(100);
        b.Property(e => e.RowVersion).IsConcurrencyToken();
        b.HasIndex(e => e.TokenHash).IsUnique();
        b.HasIndex(e => e.RefreshHash).IsUnique();
    }
}

// ── catalog.categories ────────────────────────────────────────────
public class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> b)
    {
        b.ToTable("categories", "catalog");
        b.HasKey(e => e.Id);
        b.Property(e => e.Slug).HasMaxLength(100).IsRequired();
        b.Property(e => e.Name).HasMaxLength(100).IsRequired();
        b.Property(e => e.NameEn).HasMaxLength(100);
        b.Property(e => e.Icon).HasMaxLength(50);
        b.Property(e => e.RowVersion).IsConcurrencyToken();
        b.HasIndex(e => e.Slug).IsUnique().HasFilter("deleted_at IS NULL");
        b.HasOne(e => e.Parent).WithMany(e => e.Children).HasForeignKey(e => e.ParentId);
    }
}

// ── catalog.products ──────────────────────────────────────────────
public class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> b)
    {
        b.ToTable("products", "catalog");
        b.HasKey(e => e.Id);
        b.Property(e => e.Slug).HasMaxLength(150).IsRequired();
        b.Property(e => e.Title).HasMaxLength(200).IsRequired();
        b.Property(e => e.ShortDesc).HasMaxLength(500).IsRequired();
        b.Property(e => e.FullDesc).HasDefaultValue("");
        b.Property(e => e.Price).HasColumnType("numeric(12,2)");
        b.Property(e => e.AvgRating).HasColumnType("numeric(3,2)");
        b.Property(e => e.PriceCurrency).HasMaxLength(3).HasDefaultValue("TRY");
        b.Property(e => e.Version).HasMaxLength(20).HasDefaultValue("1.0.0");
        b.Property(e => e.RowVersion).IsConcurrencyToken();

        // Enum → lowercase PostgreSQL string
        b.Property(e => e.Status)
            .HasConversion(v => v.ToString().ToLowerInvariant()
                .Replace("pendingreview", "pending_review"), // PendingReview → pending_review
             v => v switch {
                 "draft"          => ProductStatus.Draft,
                 "pending_review" => ProductStatus.PendingReview,
                 "approved"       => ProductStatus.Approved,
                 "published"      => ProductStatus.Published,
                 "rejected"       => ProductStatus.Rejected,
                 "archived"       => ProductStatus.Archived,
                 _ => ProductStatus.Draft })
            .HasMaxLength(30).HasDefaultValue("draft");

        // string[] → PostgreSQL text[]
        b.Property(e => e.Tags)
            .HasColumnType("text[]")
            .HasDefaultValue(Array.Empty<string>());

        b.HasIndex(e => e.Slug).IsUnique();
        b.HasOne(e => e.Developer).WithMany().HasForeignKey(e => e.DeveloperId);
        b.HasOne(e => e.Category).WithMany(c => c.Products).HasForeignKey(e => e.CategoryId);
        b.HasMany(e => e.SupportPlans).WithOne(sp => sp.Product).HasForeignKey(sp => sp.ProductId);
        b.HasMany(e => e.Media).WithOne(m => m.Product).HasForeignKey(m => m.ProductId);
    }
}

public class SupportPlanConfiguration : IEntityTypeConfiguration<SupportPlan>
{
    public void Configure(EntityTypeBuilder<SupportPlan> b)
    {
        b.ToTable("support_plans", "catalog");
        b.HasKey(e => e.Id);
        b.Property(e => e.Name).HasMaxLength(100).IsRequired();
        b.Property(e => e.Price).HasColumnType("numeric(12,2)");
        b.Property(e => e.Features).HasColumnType("jsonb").HasDefaultValue("[]");
        b.Property(e => e.RowVersion).IsConcurrencyToken();
        b.Property(e => e.PlanType)
            .HasConversion(v => v.ToString().ToLowerInvariant(), v => Enum.Parse<SupportPlanType>(v, true))
            .HasMaxLength(30);
    }
}

public class ProductMediaConfiguration : IEntityTypeConfiguration<ProductMedia>
{
    public void Configure(EntityTypeBuilder<ProductMedia> b)
    {
        b.ToTable("product_media", "catalog");
        b.HasKey(e => e.Id);
        b.Property(e => e.AltText).HasMaxLength(200);
        b.Property(e => e.MediaType)
            .HasConversion(v => v.ToString().ToLowerInvariant(), v => Enum.Parse<MediaType>(v, true))
            .HasMaxLength(20);
    }
}

// ── commerce.orders ───────────────────────────────────────────────
public class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> b)
    {
        b.ToTable("orders", "commerce");
        b.HasKey(e => e.Id);
        b.Property(e => e.OrderNumber).HasMaxLength(20).HasDefaultValue("");
        b.Property(e => e.TotalAmount).HasColumnType("numeric(12,2)");
        b.Property(e => e.PlatformFee).HasColumnType("numeric(12,2)");
        b.Property(e => e.SellerCommission).HasColumnType("numeric(12,2)");
        b.Property(e => e.DeveloperAmount).HasColumnType("numeric(12,2)");
        b.Property(e => e.TaxAmount).HasColumnType("numeric(12,2)");
        b.Property(e => e.Currency).HasMaxLength(3).HasDefaultValue("TRY");
        b.Property(e => e.PaymentProvider).HasMaxLength(30).HasDefaultValue("iyzico");
        b.Property(e => e.ProviderRef).HasMaxLength(200);
        b.Property(e => e.Metadata).HasColumnType("jsonb").HasDefaultValue("{}");
        b.Property(e => e.RowVersion).IsConcurrencyToken();

        b.Property(e => e.Status)
            .HasConversion(v => v.ToString().ToLowerInvariant(), v => Enum.Parse<OrderStatus>(v, true))
            .HasMaxLength(30);

        b.HasIndex(e => e.OrderNumber).IsUnique();
        b.HasOne(e => e.Customer).WithMany().HasForeignKey(e => e.CustomerId);
        b.HasOne(e => e.Seller).WithMany().HasForeignKey(e => e.SellerId);
        b.HasOne(e => e.Product).WithMany().HasForeignKey(e => e.ProductId);
        b.HasMany(e => e.Invoices).WithOne(i => i.Order).HasForeignKey(i => i.OrderId);
    }
}

public class InvoiceConfiguration : IEntityTypeConfiguration<Invoice>
{
    public void Configure(EntityTypeBuilder<Invoice> b)
    {
        b.ToTable("invoices", "commerce");
        b.HasKey(e => e.Id);
        b.Property(e => e.InvoiceNumber).HasMaxLength(30).IsRequired();
        b.Property(e => e.IssuerVkn).HasMaxLength(11).IsRequired();
        b.Property(e => e.ReceiverVkn).HasMaxLength(11);
        b.Property(e => e.ReceiverName).HasMaxLength(200).IsRequired();
        b.Property(e => e.Subtotal).HasColumnType("numeric(12,2)");
        b.Property(e => e.TaxAmount).HasColumnType("numeric(12,2)");
        b.Property(e => e.Total).HasColumnType("numeric(12,2)");
        b.Property(e => e.TaxRate).HasColumnType("numeric(5,2)");
        b.Property(e => e.InvoiceType)
            .HasConversion(v => v == InvoiceType.EArsiv ? "e_arsiv" : "e_fatura",
                v => v == "e_fatura" ? InvoiceType.EFatura : InvoiceType.EArsiv)
            .HasMaxLength(20);
        b.Property(e => e.GibStatus)
            .HasConversion(v => v.ToString().ToLowerInvariant(), v => Enum.Parse<GibStatus>(v, true))
            .HasMaxLength(30);
        b.HasIndex(e => e.InvoiceNumber).IsUnique();
    }
}

public class RefundConfiguration : IEntityTypeConfiguration<Refund>
{
    public void Configure(EntityTypeBuilder<Refund> b)
    {
        b.ToTable("refunds", "commerce");
        b.HasKey(e => e.Id);
        b.Property(e => e.Amount).HasColumnType("numeric(12,2)");
        b.Property(e => e.ProviderRef).HasMaxLength(200);
        b.Property(e => e.Status)
            .HasConversion(v => v.ToString().ToLowerInvariant(), v => Enum.Parse<RefundStatus>(v, true))
            .HasMaxLength(20);
    }
}

// ── partner ───────────────────────────────────────────────────────
public class SellerProfileConfiguration : IEntityTypeConfiguration<SellerProfile>
{
    public void Configure(EntityTypeBuilder<SellerProfile> b)
    {
        b.ToTable("seller_profiles", "partner");
        b.HasKey(e => e.Id);
        b.Property(e => e.CompanyName).HasMaxLength(200);
        b.Property(e => e.TaxNumber).HasMaxLength(11);
        b.Property(e => e.TotalSales).HasColumnType("numeric(14,2)");
        b.Property(e => e.TotalCommission).HasColumnType("numeric(14,2)");
        b.Property(e => e.RowVersion).IsConcurrencyToken();
        b.Property(e => e.CommissionTier)
            .HasConversion(v => v.ToString().ToLowerInvariant(), v => Enum.Parse<CommissionTier>(v, true))
            .HasMaxLength(20);
        b.HasIndex(e => e.UserId).IsUnique();
    }
}

public class PortfolioItemConfiguration : IEntityTypeConfiguration<PortfolioItem>
{
    public void Configure(EntityTypeBuilder<PortfolioItem> b)
    {
        b.ToTable("portfolio_items", "partner");
        b.HasKey(e => e.Id);
        b.Property(e => e.CommissionRate).HasColumnType("numeric(5,2)");
        b.Property(e => e.CustomPrice).HasColumnType("numeric(12,2)");
        b.Property(e => e.Status)
            .HasConversion(v => v.ToString().ToLowerInvariant(), v => Enum.Parse<PortfolioStatus>(v, true))
            .HasMaxLength(20);
        b.HasIndex(e => new { e.SellerId, e.ProductId }).IsUnique()
            .HasFilter("deleted_at IS NULL");
    }
}

public class CommissionLedgerConfiguration : IEntityTypeConfiguration<CommissionLedger>
{
    public void Configure(EntityTypeBuilder<CommissionLedger> b)
    {
        b.ToTable("commission_ledger", "partner");
        b.HasKey(e => e.Id);
        b.Property(e => e.Amount).HasColumnType("numeric(12,2)");
        b.Property(e => e.BalanceAfter).HasColumnType("numeric(14,2)");
        b.Property(e => e.Description).HasMaxLength(300).IsRequired();
        b.Property(e => e.EntryType)
            .HasConversion(v => v.ToString().ToLowerInvariant(), v => Enum.Parse<EntryType>(v, true))
            .HasMaxLength(30);
    }
}

// ── support.tickets ───────────────────────────────────────────────
public class TicketConfiguration : IEntityTypeConfiguration<Ticket>
{
    public void Configure(EntityTypeBuilder<Ticket> b)
    {
        b.ToTable("tickets", "support");
        b.HasKey(e => e.Id);
        b.Property(e => e.TicketNumber).HasMaxLength(20).HasDefaultValue("");
        b.Property(e => e.Subject).HasMaxLength(300).IsRequired();
        b.Property(e => e.Channel).HasMaxLength(20).HasDefaultValue("platform");
        b.Property(e => e.RowVersion).IsConcurrencyToken();
        b.Property(e => e.Tags)
            .HasColumnType("text[]")
            .HasDefaultValue(Array.Empty<string>());

        b.Property(e => e.Status)
            .HasConversion(
                v => v switch {
                    TicketStatus.InProgress      => "in_progress",
                    TicketStatus.WaitingCustomer => "waiting_customer",
                    TicketStatus.WaitingDeveloper=> "waiting_developer",
                    _ => v.ToString().ToLowerInvariant() },
                v => v switch {
                    "in_progress"       => TicketStatus.InProgress,
                    "waiting_customer"  => TicketStatus.WaitingCustomer,
                    "waiting_developer" => TicketStatus.WaitingDeveloper,
                    "resolved"          => TicketStatus.Resolved,
                    "closed"            => TicketStatus.Closed,
                    _ => TicketStatus.Open })
            .HasMaxLength(30);

        b.Property(e => e.Priority)
            .HasConversion(v => v.ToString().ToLowerInvariant(), v => Enum.Parse<TicketPriority>(v, true))
            .HasMaxLength(10);

        b.HasIndex(e => e.TicketNumber).IsUnique();
        b.HasOne(e => e.Requester).WithMany().HasForeignKey(e => e.RequesterId);
        b.HasOne(e => e.Assignee).WithMany().HasForeignKey(e => e.AssigneeId);
        b.HasOne(e => e.Product).WithMany().HasForeignKey(e => e.ProductId);
        b.HasOne(e => e.Order).WithMany().HasForeignKey(e => e.OrderId);
        b.HasMany(e => e.Messages).WithOne(m => m.Ticket).HasForeignKey(m => m.TicketId);
    }
}

public class TicketMessageConfiguration : IEntityTypeConfiguration<TicketMessage>
{
    public void Configure(EntityTypeBuilder<TicketMessage> b)
    {
        b.ToTable("ticket_messages", "support");
        b.HasKey(e => e.Id);
        b.Property(e => e.MessageType).HasMaxLength(20).HasDefaultValue("text");
    }
}

public class ReviewConfiguration : IEntityTypeConfiguration<Review>
{
    public void Configure(EntityTypeBuilder<Review> b)
    {
        b.ToTable("reviews", "support");
        b.HasKey(e => e.Id);
        b.Property(e => e.Title).HasMaxLength(200);
        b.HasIndex(e => e.OrderId).IsUnique();
        b.HasOne(e => e.Reviewer).WithMany().HasForeignKey(e => e.ReviewerId);
        b.HasOne(e => e.Product).WithMany().HasForeignKey(e => e.ProductId);
        b.HasOne(e => e.Order).WithMany().HasForeignKey(e => e.OrderId);
    }
}
