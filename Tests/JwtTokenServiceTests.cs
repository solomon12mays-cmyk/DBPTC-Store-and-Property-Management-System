using DbptcSpms.Api.Configuration;
using DbptcSpms.Api.Domain.Entities;
using DbptcSpms.Api.Domain.Enums;
using DbptcSpms.Api.Security;
using Microsoft.Extensions.Options;
using Xunit;

namespace DbptcSpms.Tests;

public class JwtTokenServiceTests
{
    private static JwtTokenService CreateService()
    {
        var options = Options.Create(new JwtOptions
        {
            Secret = "test-only-256-bit-jwt-signing-secret-key-for-automated-tests-123456",
            Issuer = "dbptc-spms",
            Audience = "dbptc-spms-clients",
            AccessTokenExpirationMinutes = 15,
            RefreshTokenExpirationDays = 7
        });
        return new JwtTokenService(options);
    }

    [Fact]
    public void RefreshTokenValidatesAsRefreshAndAccessTokenDoesNot()
    {
        var service = CreateService();
        var user = new User
        {
            Id = 1,
            Username = "dean_user",
            Email = "dean@dbptc.edu.et",
            FullName = "College Dean",
            Role = Role.DEAN,
            Active = true
        };

        var accessToken = service.GenerateAccessToken(user);
        var refreshToken = service.GenerateRefreshToken(user);

        Assert.Null(service.ValidateRefreshToken(accessToken));
        var principal = service.ValidateRefreshToken(refreshToken);
        Assert.NotNull(principal);
    }
}
