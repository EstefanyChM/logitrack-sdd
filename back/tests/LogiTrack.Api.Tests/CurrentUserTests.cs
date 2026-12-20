using System.Security.Claims;
using LogiTrack.Api;
using Microsoft.AspNetCore.Http;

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
    public void MalformedDriverIdReturnsNull()
    {
        var currentUser = CreateCurrentUser(new ClaimsPrincipal(
            new ClaimsIdentity(
            [
                new Claim("role", "Driver"),
                new Claim("driverId", "not-a-guid")
            ],
            "test")));

        Assert.Null(currentUser.DriverId);
    }

    private static CurrentUser CreateCurrentUser(ClaimsPrincipal principal)
    {
        var httpContextAccessor = new HttpContextAccessor
        {
            HttpContext = new DefaultHttpContext { User = principal }
        };
        return new CurrentUser(httpContextAccessor);
    }
}
