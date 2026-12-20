using LogiTrack.Services.Orders.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace LogiTrack.Api.Tests.Http;

[ApiController]
[Route("test/model-validation")]
public sealed class ModelValidationTestController : ControllerBase
{
    [HttpPost]
    public ActionResult<CreateOrderRequest> Echo(CreateOrderRequest request) => Ok(request);

    [HttpPost("status")]
    public ActionResult<ChangeOrderStatusRequest> ChangeStatus(
        ChangeOrderStatusRequest request) => Ok(request);
}
