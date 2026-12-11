using LogiTrack.Common;
using LogiTrack.Services.Orders.Dtos;

namespace LogiTrack.Services.Orders.Interfaces;

public interface IOrderService
{
    Task<Result<OrderResponse>> CreateAsync(
        CreateOrderRequest request,
        CancellationToken cancellationToken);

    Task<Result<OrderResponse>> AssignAsync(
        Guid orderId,
        AssignDriverRequest request,
        CancellationToken cancellationToken);

    Task<Result<OrderResponse>> ChangeStatusAsync(
        Guid orderId,
        ChangeOrderStatusRequest request,
        CancellationToken cancellationToken);

    Task<Result<IReadOnlyList<OrderResponse>>> ListAsync(
        string? status,
        Guid? driverId,
        CancellationToken cancellationToken);
}
