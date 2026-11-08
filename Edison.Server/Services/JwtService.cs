using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Edison.Server.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace Edison.Server.Services;

public class JwtService
{
    private readonly SymmetricSecurityKey _key;

    public JwtService()
    {
        _key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(ServerConfig.JwtSigningKey));
    }

    public string Issue(string username)
    {
        var claims = new[] { new Claim(JwtRegisteredClaimNames.Sub, username) };
        var credentials = new SigningCredentials(_key, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: ServerConfig.JwtIssuer,
            audience: ServerConfig.JwtAudience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(ServerConfig.JwtDurationMinutes),
            signingCredentials: credentials);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public TokenValidationParameters ValidationParameters() => new()
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = _key,
        ValidateIssuer = true,
        ValidIssuer = ServerConfig.JwtIssuer,
        ValidateAudience = true,
        ValidAudience = ServerConfig.JwtAudience,
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero
    };
}
