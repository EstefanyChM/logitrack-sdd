using System.Security.Claims;
using LogiTrack.Services;
using Microsoft.AspNetCore.Http;

namespace LogiTrack.Api;

public sealed class CurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    public string? Role => CurrentPrincipal.FindFirst("role")?.Value;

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
