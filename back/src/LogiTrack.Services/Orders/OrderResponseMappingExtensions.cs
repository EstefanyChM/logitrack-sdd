using LogiTrack.Data.Entities;
using LogiTrack.Services.Orders.Dtos;

namespace LogiTrack.Services.Orders;

internal static class OrderResponseMappingExtensions
{
    internal static OrderResponse ToResponse(this Order order)
    {
        return new OrderResponse(
            order.Id,
            order.CustomerName,
            order.DeliveryAddress,
            order.TotalAmount,
            order.Status.ToString(),
            order.DriverId,
            order.CreatedAt);
    }
}
