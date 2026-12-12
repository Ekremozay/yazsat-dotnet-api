using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using YazSat.Domain.Entities.Support;
using YazSat.Domain.Enums;
using YazSat.Infrastructure.Persistence.Configurations;

namespace YazSat.Infrastructure.Persistence.Configurations;

public class TicketConfiguration : IEntityTypeConfiguration<Ticket>
{
    public void Configure(EntityTypeBuilder<Ticket> b)
    {
        b.ToTable("tickets", "support");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.TicketNumber).HasMaxLength(20).HasDefaultValue("").IsRequired();
        b.Property(x => x.Subject).HasMaxLength(300).IsRequired();
        b.Property(x => x.Channel).HasMaxLength(20).HasDefaultValue("platform");
        b.Property(x => x.Tags).HasColumnType("text[]").HasDefaultValueSql("'{}'");
        b.Property(x => x.Status)
            .HasConversion(v => v.ToString().ToSnakeCase(), v => Enum.Parse<TicketStatus>(v, true))
            .HasMaxLength(30);
        b.Property(x => x.Priority)
            .HasConversion(v => v.ToString().ToSnakeCase(), v => Enum.Parse<TicketPriority>(v, true))
            .HasMaxLength(10);
        b.HasOne(x => x.Order).WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.SetNull);
        b.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Requester).WithMany().HasForeignKey(x => x.RequesterId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Assignee).WithMany().HasForeignKey(x => x.AssigneeId).OnDelete(DeleteBehavior.SetNull);
        b.HasIndex(x => x.TicketNumber).IsUnique().HasDatabaseName("uq_tickets_num");
        b.HasQueryFilter(x => x.DeletedAt == null);
    }
}

public class TicketMessageConfiguration : IEntityTypeConfiguration<TicketMessage>
{
    public void Configure(EntityTypeBuilder<TicketMessage> b)
    {
        b.ToTable("ticket_messages", "support");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Content).HasColumnType("text");
        b.Property(x => x.FileUrl).HasColumnType("text");
        b.Property(x => x.MessageType).HasMaxLength(20).HasDefaultValue("text");
        b.HasOne(x => x.Ticket).WithMany(t => t.Messages).HasForeignKey(x => x.TicketId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.Sender).WithMany().HasForeignKey(x => x.SenderId).OnDelete(DeleteBehavior.Restrict);
        b.HasQueryFilter(x => x.DeletedAt == null);
    }
}

public class ReviewConfiguration : IEntityTypeConfiguration<Review>
{
    public void Configure(EntityTypeBuilder<Review> b)
    {
        b.ToTable("reviews", "support");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Title).HasMaxLength(200);
        b.Property(x => x.Body).HasColumnType("text");
        b.Property(x => x.DeveloperReply).HasColumnType("text");
        b.HasOne(x => x.Order).WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Reviewer).WithMany().HasForeignKey(x => x.ReviewerId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => x.OrderId).IsUnique().HasDatabaseName("uq_reviews_order");
        b.HasQueryFilter(x => x.DeletedAt == null);
    }
}
