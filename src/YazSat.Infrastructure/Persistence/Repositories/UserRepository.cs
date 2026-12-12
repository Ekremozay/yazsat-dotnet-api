using Microsoft.EntityFrameworkCore;
using YazSat.Domain.Entities.Core;
using YazSat.Domain.Interfaces.Repositories;
using YazSat.Infrastructure.Persistence;

namespace YazSat.Infrastructure.Persistence.Repositories;

public class UserRepository(YazSatDbContext db) : IUserRepository
{
    public async Task<User?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        await db.Users.FindAsync([id], ct);

    public async Task<User?> GetByEmailAsync(string email, CancellationToken ct = default) =>
        await db.Users.FirstOrDefaultAsync(u => u.Email == email.ToLowerInvariant(), ct);

    public async Task<User?> GetWithRolesAsync(Guid userId, CancellationToken ct = default) =>
        await db.Users
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Id == userId, ct);

    public async Task<Session?> GetSessionByTokenHashAsync(string hash, CancellationToken ct = default) =>
        await db.Sessions.FirstOrDefaultAsync(s => s.TokenHash == hash && s.RevokedAt == null && s.ExpiresAt > DateTime.UtcNow, ct);

    public async Task AddSessionAsync(Session session, CancellationToken ct = default) =>
        await db.Sessions.AddAsync(session, ct);

    public async Task<bool> EmailExistsAsync(string email, CancellationToken ct = default) =>
        await db.Users.AnyAsync(u => u.Email == email.ToLowerInvariant(), ct);

    public async Task<Role?> GetRoleByNameAsync(string name, CancellationToken ct = default) =>
        await db.Roles.FirstOrDefaultAsync(r => r.Name == name, ct);

    public async Task<(IEnumerable<User> Items, int Total)> GetPagedAsync(
        int page, int size, string? search, string? role, CancellationToken ct = default)
    {
        var q = db.Users.Include(u => u.UserRoles).ThenInclude(ur => ur.Role).AsQueryable();
        if (!string.IsNullOrEmpty(search))
            q = q.Where(u => EF.Functions.ILike(u.Email, $"%{search}%") || EF.Functions.ILike(u.DisplayName, $"%{search}%"));
        if (!string.IsNullOrEmpty(role))
            q = q.Where(u => u.UserRoles.Any(ur => ur.Role.Name == role));
        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(u => u.CreatedAt).Skip((page - 1) * size).Take(size).ToListAsync(ct);
        return (items, total);
    }

    public async Task AddAsync(User entity, CancellationToken ct = default) => await db.Users.AddAsync(entity, ct);
    public async Task AddAsync(UserRole entity, CancellationToken ct = default) => await db.UserRoles.AddAsync(entity, ct);
    public void Update(User entity) => db.Users.Update(entity);
    public void Update(Session entity) => db.Sessions.Update(entity);
    public void Remove(User entity) => db.Users.Remove(entity);
}
