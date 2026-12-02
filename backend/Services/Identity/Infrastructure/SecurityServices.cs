using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using BobbyGames.Identity.Application;
using BobbyGames.Identity.Core;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;

namespace BobbyGames.Identity.Infrastructure;

public sealed class PasswordService : IPasswordService
{
    private readonly PasswordHasher<User> hasher = new();
    public string Hash(User user, string password) => hasher.HashPassword(user, password);
    public bool Verify(User user, string password) =>
        hasher.VerifyHashedPassword(user, user.PasswordHash, password) != PasswordVerificationResult.Failed;
}

public sealed class TokenService : ITokenService, IDisposable
{
    private readonly RSA rsa = RSA.Create();
    public TokenService(IConfiguration configuration) => rsa.ImportFromPem(File.ReadAllText(configuration["Jwt:PrivateKeyPath"]
        ?? throw new InvalidOperationException("Jwt:PrivateKeyPath is required")));

    public string Create(User user)
    {
        var claims = new[]
        {
            new Claim("sub", user.Id.ToString()),
            new Claim("role", user.Role.ToString().ToLowerInvariant()),
            new Claim("jti", Guid.NewGuid().ToString())
        };
        var token = new JwtSecurityToken("BobbyGames.Identity", "BobbyGames.Web", claims,
            expires: DateTime.UtcNow.AddHours(2),
            signingCredentials: new SigningCredentials(new RsaSecurityKey(rsa), SecurityAlgorithms.RsaSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public void Dispose() => rsa.Dispose();
}
