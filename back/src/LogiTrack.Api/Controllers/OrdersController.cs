using LogiTrack.Api.Authorization;
using LogiTrack.Api.Http;
using LogiTrack.Services.Orders.Dtos;
using LogiTrack.Services.Orders.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LogiTrack.Api.Controllers;

[ApiController]
[Route("api/v1/orders")]
public sealed class OrdersController(IOrderService orderService) : ControllerBase
{
    [HttpPost]
    [Authorize(Policy = ApiAuthorizationPolicies.Operator)]
    public async Task<IActionResult> Create(
        [FromBody] CreateOrderRequest request,
        CancellationToken cancellationToken)
    {
        var result = await orderService.CreateAsync(request, cancellationToken);
        return result.ToActionResult(order =>
            Created($"/api/v1/orders/{order.Id}", order));
    }

    [HttpGet]
    [Authorize]
    public async Task<IActionResult> List(
        [FromQuery] string? status,
        [FromQuery] Guid? driverId,
        CancellationToken cancellationToken)
    {
        var result = await orderService.ListAsync(status, driverId, cancellationToken);
        return result.ToActionResult();
    }

    [HttpPut("{id}/assign")]
    [Authorize(Policy = ApiAuthorizationPolicies.Operator)]
    public async Task<IActionResult> Assign(
        Guid id,
        [FromBody] AssignDriverRequest request,
        CancellationToken cancellationToken)
    {
        var result = await orderService.AssignAsync(id, request, cancellationToken);
        return result.ToActionResult();
    }

    [HttpPatch("{id}/status")]
    [Authorize(Policy = ApiAuthorizationPolicies.Driver)]
    public async Task<IActionResult> ChangeStatus(
        Guid id,
        [FromBody] ChangeOrderStatusRequest request,
        CancellationToken cancellationToken)
    {
        var result = await orderService.ChangeStatusAsync(id, request, cancellationToken);
        return result.ToActionResult();
    }
}
