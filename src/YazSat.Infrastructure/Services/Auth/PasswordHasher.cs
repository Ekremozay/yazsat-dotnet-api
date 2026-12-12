using BCrypt.Net;
using YazSat.Domain.Interfaces.Services;

namespace YazSat.Infrastructure.Services.Auth;

public class PasswordHasher : IPasswordHasher
{
    public string Hash(string password)    => BCrypt.Net.BCrypt.HashPassword(password, workFactor: 12);
    public bool Verify(string password, string hash) => BCrypt.Net.BCrypt.Verify(password, hash);
}
