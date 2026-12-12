using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using YazSat.Domain.Entities.Core;

namespace YazSat.Infrastructure.Persistence.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> b)
    {
        b.ToTable("users", "core");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Email).HasMaxLength(255).IsRequired();
        b.Property(x => x.PasswordHash).HasMaxLength(255).IsRequired();
        b.Property(x => x.DisplayName).HasMaxLength(100).IsRequired();
        b.Property(x => x.Phone).HasMaxLength(20);
        b.Property(x => x.Locale).HasMaxLength(10).HasDefaultValue("tr-TR");
        b.Property(x => x.Timezone).HasMaxLength(50).HasDefaultValue("Europe/Istanbul");
        b.Property(x => x.Metadata).HasColumnType("jsonb").HasDefaultValueSql("'{}'");
        b.HasQueryFilter(x => x.DeletedAt == null);
        b.HasIndex(x => x.Email).IsUnique().HasFilter("deleted_at IS NULL").HasDatabaseName("uq_users_email");
    }
}

public class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> b)
    {
        b.ToTable("roles", "core");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Name).HasMaxLength(50).IsRequired();
        b.Property(x => x.Permissions).HasColumnType("jsonb").HasDefaultValueSql("'[]'");
        b.HasIndex(x => x.Name).IsUnique().HasDatabaseName("uq_roles_name");
    }
}

public class UserRoleConfiguration : IEntityTypeConfiguration<UserRole>
{
    public void Configure(EntityTypeBuilder<UserRole> b)
    {
        b.ToTable("user_roles", "core");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.HasOne(x => x.User).WithMany(u => u.UserRoles).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.Role).WithMany(r => r.UserRoles).HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.UserId, x.RoleId }).IsUnique().HasDatabaseName("uq_user_roles");
    }
}

public class SessionConfiguration : IEntityTypeConfiguration<Session>
{
    public void Configure(EntityTypeBuilder<Session> b)
    {
        b.ToTable("sessions", "core");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.TokenHash).HasMaxLength(255).IsRequired();
        b.Property(x => x.RefreshHash).HasMaxLength(255).IsRequired();
        b.Property(x => x.UserAgent).HasColumnType("text");
        b.HasOne(x => x.User).WithMany(u => u.Sessions).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        b.HasIndex(x => x.TokenHash).IsUnique().HasDatabaseName("uq_sessions_token");
        b.HasIndex(x => x.RefreshHash).IsUnique().HasDatabaseName("uq_sessions_refresh");
        b.HasQueryFilter(x => x.DeletedAt == null);
    }
}
