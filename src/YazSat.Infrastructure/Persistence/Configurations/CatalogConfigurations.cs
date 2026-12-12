using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using YazSat.Domain.Entities.Catalog;
using YazSat.Domain.Enums;

namespace YazSat.Infrastructure.Persistence.Configurations;

public class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> b)
    {
        b.ToTable("categories", "catalog");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Slug).HasMaxLength(100).IsRequired();
        b.Property(x => x.Name).HasMaxLength(100).IsRequired();
        b.HasOne(x => x.Parent).WithMany(c => c.Children).HasForeignKey(x => x.ParentId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => x.Slug).IsUnique().HasFilter("deleted_at IS NULL").HasDatabaseName("uq_categories_slug");
        b.HasQueryFilter(x => x.DeletedAt == null);
    }
}

public class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> b)
    {
        b.ToTable("products", "catalog");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Slug).HasMaxLength(150).IsRequired();
        b.Property(x => x.Title).HasMaxLength(200).IsRequired();
        b.Property(x => x.ShortDesc).HasMaxLength(500).IsRequired();
        b.Property(x => x.FullDesc).HasColumnType("text").HasDefaultValue("");
        b.Property(x => x.Price).HasColumnType("numeric(12,2)");
        b.Property(x => x.AvgRating).HasColumnType("numeric(3,2)");
        b.Property(x => x.PriceCurrency).HasMaxLength(3).HasDefaultValue("TRY");
        b.Property(x => x.Tags).HasColumnType("text[]").HasDefaultValueSql("'{}'");
        // PostgreSQL lowercase enum storage
        b.Property(x => x.Status)
            .HasConversion(v => v.ToString().ToSnakeCase(), v => Enum.Parse<ProductStatus>(v, true))
            .HasMaxLength(30).HasDefaultValue("draft");
        b.HasOne(x => x.Developer).WithMany().HasForeignKey(x => x.DeveloperId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Category).WithMany(c => c.Products).HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.SetNull);
        b.HasIndex(x => x.Slug).IsUnique().HasDatabaseName("uq_products_slug");
        b.HasIndex(x => x.DeveloperId).HasFilter("deleted_at IS NULL").HasDatabaseName("idx_products_developer");
        b.HasQueryFilter(x => x.DeletedAt == null);
    }
}

public class SupportPlanConfiguration : IEntityTypeConfiguration<SupportPlan>
{
    public void Configure(EntityTypeBuilder<SupportPlan> b)
    {
        b.ToTable("support_plans", "catalog");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Name).HasMaxLength(100).IsRequired();
        b.Property(x => x.Price).HasColumnType("numeric(12,2)");
        b.Property(x => x.Features).HasColumnType("jsonb").HasDefaultValueSql("'[]'");
        b.Property(x => x.PlanType)
            .HasConversion(v => v.ToString().ToSnakeCase(), v => Enum.Parse<SupportPlanType>(v, true))
            .HasMaxLength(30);
        b.HasOne(x => x.Product).WithMany(p => p.SupportPlans).HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Cascade);
        b.HasQueryFilter(x => x.DeletedAt == null);
    }
}

public class ProductMediaConfiguration : IEntityTypeConfiguration<ProductMedia>
{
    public void Configure(EntityTypeBuilder<ProductMedia> b)
    {
        b.ToTable("product_media", "catalog");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Url).HasColumnType("text").IsRequired();
        b.Property(x => x.MediaType)
            .HasConversion(v => v.ToString().ToSnakeCase(), v => Enum.Parse<MediaType>(v, true))
            .HasMaxLength(20);
        b.HasOne(x => x.Product).WithMany(p => p.Media).HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Cascade);
        b.HasQueryFilter(x => x.DeletedAt == null);
    }
}

// Extension: enum -> snake_case
public static class StringExtensions
{
    public static string ToSnakeCase(this string str) =>
        string.Concat(str.Select((c, i) => i > 0 && char.IsUpper(c) ? "_" + c : c.ToString())).ToLower();
}
