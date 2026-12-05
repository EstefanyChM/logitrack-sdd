using System.Security.Claims;
using LogiTrack.Api;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace LogiTrack.Api.Tests;

public sealed class CurrentUserTests
{
    [Fact]
    public void ReadsOperatorRole()
    {
        var currentUser = CreateCurrentUser(new ClaimsPrincipal(
            new ClaimsIdentity([new Claim("role", "Operator")], "test")));

        Assert.Equal("Operator", currentUser.Role);
        Assert.Null(currentUser.DriverId);
    }

    [Fact]
    public void ReadsDriverRoleAndId()
    {
        var driverId = Guid.NewGuid();
        var currentUser = CreateCurrentUser(new ClaimsPrincipal(
            new ClaimsIdentity(
            [
                new Claim("role", "Driver"),
                new Claim("driverId", driverId.ToString())
            ],
            "test")));

        Assert.Equal("Driver", currentUser.Role);
        Assert.Equal(driverId, currentUser.DriverId);
    }

    [Fact]
    public void MissingClaimsReturnNull()
    {
        var currentUser = CreateCurrentUser(new ClaimsPrincipal(new ClaimsIdentity()));

        Assert.Null(currentUser.Role);
        Assert.Null(currentUser.DriverId);
    }

    [Fact]
    public void DriverWithoutDriverIdRemainsUnidentified()
    {
        var currentUser = CreateCurrentUser(new ClaimsPrincipal(
            new ClaimsIdentity([new Claim("role", "Driver")], "test")));

        Assert.Equal("Driver", currentUser.Role);
        Assert.Null(currentUser.DriverId);
    }

    [Fact]
    public void MalformedDriverIdThrows()
    {
        var currentUser = CreateCurrentUser(new ClaimsPrincipal(
            new ClaimsIdentity(
            [
                new Claim("role", "Driver"),
                new Claim("driverId", "not-a-guid")
            ],
            "test")));

        Assert.Throws<FormatException>(() => currentUser.DriverId);
    }

    [Fact]
    public void ResolvingCurrentUserDoesNotLogTokenOrPasswordClaims()
    {
        const string tokenSentinel = "test-token-sentinel";
        const string passwordSentinel = "test-password-sentinel";
        using var provider = new CapturingLoggerProvider();
        using var loggerFactory = LoggerFactory.Create(logging =>
            logging.SetMinimumLevel(LogLevel.Debug).AddProvider(provider));
        var principal = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim("role", "Operator"),
            new Claim("access_token", tokenSentinel),
            new Claim("password", passwordSentinel)
        ], "test"));
        var currentUser = CreateCurrentUser(principal, loggerFactory);

        _ = currentUser.Role;
        _ = currentUser.DriverId;

        Assert.DoesNotContain(provider.Entries, entry => entry.Contains(tokenSentinel, StringComparison.Ordinal));
        Assert.DoesNotContain(provider.Entries, entry => entry.Contains(passwordSentinel, StringComparison.Ordinal));
    }

    private static CurrentUser CreateCurrentUser(
        ClaimsPrincipal principal,
        ILoggerFactory? loggerFactory = null)
    {
        var httpContextAccessor = new HttpContextAccessor
        {
            HttpContext = new DefaultHttpContext { User = principal }
        };
        var logger = loggerFactory?.CreateLogger<CurrentUser>() ?? NullLogger<CurrentUser>.Instance;
        return new CurrentUser(httpContextAccessor, logger);
    }
}
