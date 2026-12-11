using LogiTrack.Api.Authorization;
using LogiTrack.Api.Http;
using LogiTrack.Services.Drivers.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LogiTrack.Api.Controllers;

[ApiController]
[Route("api/v1/drivers")]
public sealed class DriversController(IDriverService driverService) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = ApiAuthorizationPolicies.Operator)]
    public async Task<IActionResult> List(
        [FromQuery] bool? active,
        CancellationToken cancellationToken)
    {
        var result = await driverService.ListAsync(active, cancellationToken);
        return result.ToActionResult();
    }
}
