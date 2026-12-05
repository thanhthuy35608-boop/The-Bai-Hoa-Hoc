using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using ChemistryCardGame.Application.Ports;
using ChemistryCardGame.Core.Common;
using ChemistryCardGame.Core.Players;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace ChemistryCardGame.Infrastructure.Security;

public sealed class JwtTokenGenerator : ITokenGenerator
{
    public const string DefaultDevSecret = "HoaHocChienThuat_Nhom2_MI4090_SuperSecretKey_2026_ChangeMe!";
    private readonly IConfiguration _config;
    private readonly IClockProvider _clock;

    public JwtTokenGenerator(IConfiguration config, IClockProvider clock)
    {
        _config = config;
        _clock = clock;
    }

    public (string Token, DateTime ExpiresAtUtc) Generate(PlayerAccount account)
    {
        var secret = _config["Jwt:Secret"];
        if (string.IsNullOrWhiteSpace(secret) || secret.Length < 32)
            secret = DefaultDevSecret;

        var issuer = _config["Jwt:Issuer"] ?? "ChemistryCardGame.WebApi";
        var audience = _config["Jwt:Audience"] ?? "ChemistryCardGame.Client";
        var expireMinutes = int.TryParse(_config["Jwt:ExpireMinutes"], out var mins) && mins > 0 ? mins : 720;

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var now = _clock.UtcNow;
        var expires = now.AddMinutes(expireMinutes);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, account.PlayerId.ToString()),
            new Claim(ClaimTypes.NameIdentifier, account.PlayerId.ToString()),
            new Claim(JwtRegisteredClaimNames.UniqueName, account.Username),
            new Claim("displayName", account.Profile.DisplayName)
        };

        var jwt = new JwtSecurityToken(issuer, audience, claims, notBefore: now, expires: expires, signingCredentials: creds);
        var token = new JwtSecurityTokenHandler().WriteToken(jwt);
        return (token, expires);
    }
}
