using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using YazSat.Domain.Interfaces.Services;

namespace YazSat.Infrastructure.Services.Auth;

public class JwtTokenService(IConfiguration config) : ITokenService
{
    private readonly string _secret   = config["Jwt:Secret"]      ?? throw new InvalidOperationException("Jwt:Secret eksik");
    private readonly string _issuer   = config["Jwt:Issuer"]      ?? "yazsat";
    private readonly string _audience = config["Jwt:Audience"]    ?? "yazsat-clients";
    private readonly int    _expireH  = int.Parse(config["Jwt:ExpiresHours"] ?? "24");

    public string GenerateAccessToken(Guid userId, string email, IEnumerable<string> roles)
    {
        var key    = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_secret));
        var creds  = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new(JwtRegisteredClaimNames.Email, email),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(JwtRegisteredClaimNames.Iat,
                DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(),
                ClaimValueTypes.Integer64),
        };
        claims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));

        var token = new JwtSecurityToken(
            issuer:   _issuer,
            audience: _audience,
            claims:   claims,
            expires:  DateTime.UtcNow.AddHours(_expireH),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public string GenerateRefreshToken()
    {
        var bytes = new byte[64];
        RandomNumberGenerator.Fill(bytes);
        return Convert.ToBase64String(bytes);
    }

    public string HashToken(string token)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(token));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    public (Guid userId, string email, IEnumerable<string> roles)? ValidateAccessToken(string token)
    {
        try
        {
            var handler    = new JwtSecurityTokenHandler();
            var key        = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_secret));
            var parameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey        = key,
                ValidateIssuer          = true,
                ValidIssuer             = _issuer,
                ValidateAudience        = true,
                ValidAudience           = _audience,
                ValidateLifetime        = true,
                ClockSkew               = TimeSpan.Zero,
            };

            var principal = handler.ValidateToken(token, parameters, out _);
            var userId    = Guid.Parse(principal.FindFirstValue(JwtRegisteredClaimNames.Sub)!);
            var email     = principal.FindFirstValue(JwtRegisteredClaimNames.Email)!;
            var roles     = principal.FindAll(ClaimTypes.Role).Select(c => c.Value);
            return (userId, email, roles);
        }
        catch
        {
            return null;
        }
    }
}

public class BcryptPasswordService : IPasswordService
{
    public string Hash(string plainText)    => BCrypt.Net.BCrypt.HashPassword(plainText, workFactor: 12);
    public bool   Verify(string plain, string hash) => BCrypt.Net.BCrypt.Verify(plain, hash);
}
