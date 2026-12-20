namespace LogiTrack.Services.Orders.Dtos;

public sealed record OrderResponse(
    Guid Id,
    string CustomerName,
    string DeliveryAddress,
    decimal TotalAmount,
    string Status,
    Guid? DriverId,
    DateTimeOffset CreatedAt);
