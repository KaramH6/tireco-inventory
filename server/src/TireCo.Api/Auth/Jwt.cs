using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using TireCo.Core.Entities;
using TireCo.Core.Interfaces;

namespace TireCo.Api.Auth;

public record JwtSettings(string Key, string Issuer, string Audience)
{
    public SymmetricSecurityKey SigningKey => new(Encoding.UTF8.GetBytes(Key));

    // Development without a configured key gets a random one: tokens die with the process, nothing is committed.
    public static JwtSettings From(IConfiguration config, IHostEnvironment env)
    {
        var key = config["Jwt:Key"];
        if (string.IsNullOrEmpty(key))
        {
            if (!env.IsDevelopment()) throw new InvalidOperationException("Jwt:Key is not configured.");
            key = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));
        }
        return new(key, config["Jwt:Issuer"] ?? "TireCo", config["Jwt:Audience"] ?? "TireCo");
    }
}

public class JwtTokenIssuer(JwtSettings settings) : ITokenIssuer
{
    public (string Token, DateTime ExpiresAt) Issue(User user, int lifetimeMinutes)
    {
        var expires = DateTime.UtcNow.AddMinutes(lifetimeMinutes);
        var token = new JwtSecurityToken(settings.Issuer, settings.Audience,
            [new("sub", user.UserId.ToString()), new("name", user.FullName), new("role", user.Role.RoleName)],
            expires: expires, signingCredentials: new(settings.SigningKey, SecurityAlgorithms.HmacSha256));
        return (new JwtSecurityTokenHandler().WriteToken(token), expires);
    }
}

public static class ClaimsPrincipalExtensions
{
    public static int GetUserId(this ClaimsPrincipal principal) => int.Parse(principal.FindFirstValue("sub")!);
}
