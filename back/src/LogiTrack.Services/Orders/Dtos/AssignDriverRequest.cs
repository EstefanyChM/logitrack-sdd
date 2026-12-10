using System.ComponentModel.DataAnnotations;

namespace LogiTrack.Services.Orders.Dtos;

public sealed record AssignDriverRequest([param: Required] Guid? DriverId);
