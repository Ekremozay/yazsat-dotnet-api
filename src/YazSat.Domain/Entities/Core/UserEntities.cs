using YazSat.Domain.Common;
using YazSat.Domain.Events;
using YazSat.Domain.Exceptions;
namespace YazSat.Domain.Entities.Core;

public class User : BaseEntity
{
    public string Email { get; private set; } = default!;
    public DateTime? EmailVerifiedAt { get; private set; }
    public string? Phone { get; private set; }
    public string PasswordHash { get; private set; } = default!;
    public string DisplayName { get; private set; } = default!;
    public string? AvatarUrl { get; private set; }
    public string Locale { get; private set; } = "tr-TR";
    public string Timezone { get; private set; } = "Europe/Istanbul";
    public DateTime? LastLoginAt { get; private set; }
    public int FailedLoginCount { get; private set; }
    public DateTime? LockedUntil { get; private set; }
    public DateTime? AnonymizeAt { get; private set; }
    public ICollection<UserRole> UserRoles { get; private set; } = [];
    public ICollection<Session> Sessions { get; private set; } = [];
    private User() { }
    public static User Create(string email, string passwordHash, string displayName)
    {
        var u = new User { Email = email.Trim().ToLowerInvariant(), PasswordHash = passwordHash, DisplayName = displayName.Trim() };
        u.AddDomainEvent(new UserRegisteredEvent(u.Id, u.Email));
        return u;
    }
    public void RecordLogin() { LastLoginAt = DateTime.UtcNow; FailedLoginCount = 0; LockedUntil = null; }
    public void RecordFailedLogin(int max = 5, int lockMin = 15)
    {
        FailedLoginCount++;
        if (FailedLoginCount >= max) LockedUntil = DateTime.UtcNow.AddMinutes(lockMin);
    }
    public bool IsLocked => LockedUntil.HasValue && LockedUntil > DateTime.UtcNow;
    public void VerifyEmail() { if (!EmailVerifiedAt.HasValue) { EmailVerifiedAt = DateTime.UtcNow; AddDomainEvent(new UserEmailVerifiedEvent(Id)); } }
    public void UpdateProfile(string displayName, string? avatarUrl = null) { DisplayName = displayName.Trim(); if (avatarUrl is not null) AvatarUrl = avatarUrl; }
    public void ChangePasswordHash(string h) => PasswordHash = h;
    public bool HasRole(string name) => UserRoles.Any(ur => ur.Role.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
    public void SetActive(bool active) { IsActive = active; if (!active) DeletedAt = null; }
}

public class Role : BaseEntity
{
    public string Name { get; private set; } = default!;
    public string? Description { get; private set; }
    public string Permissions { get; private set; } = "[]";
    public bool IsSystem { get; private set; }
    public ICollection<UserRole> UserRoles { get; private set; } = [];
    private Role() { }
    public static Role Create(string name, string? desc = null, bool isSystem = false) =>
        new() { Name = name, Description = desc, IsSystem = isSystem };
}

public class UserRole : BaseEntity
{
    public Guid UserId { get; private set; }
    public Guid RoleId { get; private set; }
    public DateTime GrantedAt { get; private set; } = DateTime.UtcNow;
    public Guid? GrantedBy { get; private set; }
    public User User { get; private set; } = default!;
    public Role Role { get; private set; } = default!;
    private UserRole() { }
    public static UserRole Create(Guid userId, Guid roleId, Guid? grantedBy = null) =>
        new() { UserId = userId, RoleId = roleId, GrantedBy = grantedBy };
}

public class Session : BaseEntity
{
    public Guid UserId { get; private set; }
    public string TokenHash { get; private set; } = default!;
    public string RefreshHash { get; private set; } = default!;
    public string? IpAddress { get; private set; }
    public string? UserAgent { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public DateTime? RevokedAt { get; private set; }
    public string? DeviceId { get; private set; }
    public User User { get; private set; } = default!;
    public bool IsValid => RevokedAt is null && ExpiresAt > DateTime.UtcNow;
    private Session() { }
    public static Session Create(Guid userId, string tokenHash, string refreshHash, DateTime expiresAt, string? ip = null, string? ua = null) =>
        new() { UserId = userId, TokenHash = tokenHash, RefreshHash = refreshHash, ExpiresAt = expiresAt, IpAddress = ip, UserAgent = ua };
    public void Revoke() => RevokedAt = DateTime.UtcNow;
}
