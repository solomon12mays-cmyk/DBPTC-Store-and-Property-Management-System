using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using DbptcSpms.Api.Configuration;
using DbptcSpms.Api.Domain.Entities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace DbptcSpms.Api.Security;

public sealed class JwtTokenService
{
    public const string TokenTypeClaim = "token_type";
    public const string AccessTokenType = "ACCESS";
    public const string RefreshTokenType = "REFRESH";

    private readonly JwtOptions _options;
    private readonly SymmetricSecurityKey _signingKey;

    public JwtTokenService(IOptions<JwtOptions> options)
    {
        _options = options.Value;
        var keyBytes = Encoding.UTF8.GetBytes(_options.Secret);
        if (keyBytes.Length < 32)
        {
            throw new InvalidOperationException("JWT secret must be at least 32 bytes long.");
        }
        _signingKey = new SymmetricSecurityKey(keyBytes);
    }

    public string GenerateAccessToken(User user) =>
        BuildToken(user, AccessTokenType, DateTime.UtcNow.AddMinutes(_options.AccessTokenExpirationMinutes));

    public string GenerateRefreshToken(User user) =>
        BuildToken(user, RefreshTokenType, DateTime.UtcNow.AddDays(_options.RefreshTokenExpirationDays));

    public ClaimsPrincipal? ValidateRefreshToken(string token)
    {
        var handler = new JwtSecurityTokenHandler();
        try
        {
            var principal = handler.ValidateToken(token, new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = _options.Issuer,
                ValidateAudience = true,
                ValidAudience = _options.Audience,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = _signingKey,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero
            }, out _);

            var tokenType = principal.FindFirst(TokenTypeClaim)?.Value;
            return tokenType == RefreshTokenType ? principal : null;
        }
        catch
        {
            return null;
        }
    }

    private string BuildToken(User user, string tokenType, DateTime expiresUtc)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new("uid", user.Id.ToString()),
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Username),
            new(ClaimTypes.Role, user.Role.ToString()),
            new(TokenTypeClaim, tokenType)
        };

        if (user.DepartmentId.HasValue)
        {
            claims.Add(new Claim("department_id", user.DepartmentId.Value.ToString()));
        }
        if (user.StreamId.HasValue)
        {
            claims.Add(new Claim("stream_id", user.StreamId.Value.ToString()));
        }

        var credentials = new SigningCredentials(_signingKey, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: expiresUtc,
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
