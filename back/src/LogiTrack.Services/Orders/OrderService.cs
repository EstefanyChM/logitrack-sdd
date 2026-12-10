using LogiTrack.Common;
using LogiTrack.Data.Entities;
using LogiTrack.Data.Repositories;
using LogiTrack.Services.Orders.Dtos;
using LogiTrack.Services.Orders.Interfaces;

namespace LogiTrack.Services.Orders;

public sealed class OrderService(
    IOrderRepository orders,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : IOrderService
{
    public async Task<Result<OrderResponse>> CreateAsync(
        CreateOrderRequest request,
        CancellationToken cancellationToken)
    {
        var creationResult = Order.Create(
            request.CustomerName ?? string.Empty,
            request.DeliveryAddress ?? string.Empty,
            request.TotalAmount ?? 0m,
            timeProvider.GetUtcNow());

        if (creationResult.IsFailure)
        {
            return Result<OrderResponse>.Failure(
                creationResult.Error
                ?? throw new InvalidOperationException("A failed result must contain an error."));
        }

        var order = creationResult.Value;
        await orders.AddAsync(order, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var response = new OrderResponse(
            order.Id,
            order.CustomerName,
            order.DeliveryAddress,
            order.TotalAmount,
            order.Status.ToString(),
            order.DriverId,
            order.CreatedAt);

        return Result<OrderResponse>.Success(response);
    }
}
