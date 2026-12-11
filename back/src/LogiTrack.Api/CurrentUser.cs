using System.Security.Claims;
using LogiTrack.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace LogiTrack.Api;

public sealed class CurrentUser(
    IHttpContextAccessor httpContextAccessor,
    ILogger<CurrentUser> logger) : ICurrentUser
{
    public string? Role
    {
        get
        {
            logger.LogDebug("Resolved current user context");
            return CurrentPrincipal.FindFirst("role")?.Value;
        }
    }

    public Guid? DriverId
    {
        get
        {
            var claim = CurrentPrincipal.FindFirst("driverId");
            return Guid.TryParse(claim?.Value, out var driverId) ? driverId : null;
        }
    }

    private ClaimsPrincipal CurrentPrincipal =>
        httpContextAccessor.HttpContext?.User ?? new ClaimsPrincipal();
}
