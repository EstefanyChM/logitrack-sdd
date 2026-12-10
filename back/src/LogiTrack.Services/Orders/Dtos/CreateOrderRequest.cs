using System.ComponentModel.DataAnnotations;

namespace LogiTrack.Services.Orders.Dtos;

public sealed record CreateOrderRequest(
    [param: Required(AllowEmptyStrings = true)] string? CustomerName,
    [param: Required(AllowEmptyStrings = true)] string? DeliveryAddress,
    [param: Required] decimal? TotalAmount);
