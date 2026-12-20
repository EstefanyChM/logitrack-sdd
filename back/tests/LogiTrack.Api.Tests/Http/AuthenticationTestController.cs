using LogiTrack.Api.Authorization;
using LogiTrack.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LogiTrack.Api.Tests.Http;

[ApiController]
[Route("test/auth")]
public sealed class AuthenticationTestController(ICurrentUser currentUser) : ControllerBase
{
    [Authorize(Policy = ApiAuthorizationPolicies.Operator)]
    [HttpGet("operator")]
    public IActionResult OperatorOnly() => Ok();

    [Authorize(Policy = ApiAuthorizationPolicies.Driver)]
    [HttpGet("driver")]
    public IActionResult DriverOnly() => Ok();

    [Authorize]
    [HttpGet("me")]
    public IActionResult Me() => Ok(new
    {
        role = currentUser.Role,
        driverId = currentUser.DriverId
    });

    [Authorize]
    [HttpGet("throw")]
    public IActionResult Throw() => throw new InvalidOperationException("detalle secreto");
}
