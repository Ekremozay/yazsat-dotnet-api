using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using YazSat.Domain.Common;
using YazSat.Domain.Entities.Catalog;
using YazSat.Domain.Entities.Commerce;
using YazSat.Domain.Entities.Core;
using YazSat.Domain.Entities.Partner;
using YazSat.Domain.Entities.Support;
using YazSat.Domain.Enums;
using YazSat.Domain.Interfaces.Services;

namespace YazSat.Infrastructure.Persistence;

public class YazSatDbContext(DbContextOptions<YazSatDbContext> options, ICurrentUserService? currentUser = null)
    : DbContext(options)
{
    // core
    public DbSet<User>     Users     { get; set; } = default!;
    public DbSet<Role>     Roles     { get; set; } = default!;
    public DbSet<UserRole> UserRoles { get; set; } = default!;
    public DbSet<Session>  Sessions  { get; set; } = default!;

    // catalog
    public DbSet<Category>     Categories     { get; set; } = default!;
    public DbSet<Product>      Products       { get; set; } = default!;
    public DbSet<SupportPlan>  SupportPlans   { get; set; } = default!;
    public DbSet<ProductMedia> ProductMedia   { get; set; } = default!;

    // commerce
    public DbSet<Order>   Orders   { get; set; } = default!;
    public DbSet<Invoice> Invoices { get; set; } = default!;
    public DbSet<Refund>  Refunds  { get; set; } = default!;

    // partner
    public DbSet<SellerProfile>    SellerProfiles    { get; set; } = default!;
    public DbSet<PortfolioItem>    PortfolioItems    { get; set; } = default!;
    public DbSet<CommissionLedger> CommissionLedgers { get; set; } = default!;

    // support
    public DbSet<Ticket>        Tickets        { get; set; } = default!;
    public DbSet<TicketMessage> TicketMessages { get; set; } = default!;
    public DbSet<Review>        Reviews        { get; set; } = default!;

    protected override void OnModelCreating(ModelBuilder mb)
    {
        base.OnModelCreating(mb);
        mb.ApplyConfigurationsFromAssembly(typeof(YazSatDbContext).Assembly);

        // PostgreSQL schemas
        mb.HasDefaultSchema("core");
    }

    public override async Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        // Audit: updated_at otomatik
        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State == EntityState.Modified)
                entry.Entity.UpdatedAt = DateTime.UtcNow;
        }

        // Domain events dispatch (basit implementasyon)
        var entities = ChangeTracker.Entries<BaseEntity>()
            .Where(e => e.Entity.DomainEvents.Count != 0)
            .Select(e => e.Entity)
            .ToList();

        var result = await base.SaveChangesAsync(ct);

        foreach (var entity in entities)
            entity.ClearDomainEvents();

        return result;
    }
}
