using LogiTrack.Common;
using LogiTrack.Data.Entities;
using LogiTrack.Data.Repositories;
using LogiTrack.Services;
using LogiTrack.Services.Orders.Dtos;
using LogiTrack.Services.Orders.Interfaces;

namespace LogiTrack.Services.Orders;

public sealed class OrderService(
    IOrderRepository orders,
    IDriverRepository drivers,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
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
        var saveResult = await unitOfWork.SaveChangesAsync(cancellationToken);
        if (saveResult.IsFailure)
        {
            return Result<OrderResponse>.Failure(
                saveResult.Error
                ?? throw new InvalidOperationException("A failed result must contain an error."));
        }

        return Result<OrderResponse>.Success(order.ToResponse());
    }

    public async Task<Result<OrderResponse>> AssignAsync(
        Guid orderId,
        AssignDriverRequest request,
        CancellationToken cancellationToken)
    {
        if (!request.DriverId.HasValue)
        {
            return Result<OrderResponse>.Failure(
                new ValidationError(
                    "Los datos de asignación no son válidos.",
                    new Dictionary<string, string[]>
                    {
                        ["driverId"] = ["Es obligatorio."]
                    }));
        }

        var order = await orders.GetByIdAsync(orderId, cancellationToken);
        if (order is null)
        {
            return Result<OrderResponse>.Failure(
                Error.NotFound("order.not_found", "No se encontró el pedido."));
        }

        var driver = await drivers.GetByIdAsync(request.DriverId.Value, cancellationToken);
        if (driver is null)
        {
            return Result<OrderResponse>.Failure(
                Error.NotFound("driver.not_found", "No se encontró el conductor."));
        }

        var assignmentResult = order.AssignDriver(driver);
        if (assignmentResult.IsFailure)
        {
            return Result<OrderResponse>.Failure(
                assignmentResult.Error
                ?? throw new InvalidOperationException("A failed result must contain an error."));
        }

        var saveResult = await unitOfWork.SaveChangesAsync(cancellationToken);
        if (saveResult.IsFailure)
        {
            return Result<OrderResponse>.Failure(
                saveResult.Error
                ?? throw new InvalidOperationException("A failed result must contain an error."));
        }

        return Result<OrderResponse>.Success(order.ToResponse());
    }

    public async Task<Result<OrderResponse>> ChangeStatusAsync(
        Guid orderId,
        ChangeOrderStatusRequest request,
        CancellationToken cancellationToken)
    {
        if (!request.NewStatus.HasValue)
        {
            return Result<OrderResponse>.Failure(
                new ValidationError(
                    "El estado solicitado es obligatorio.",
                    new Dictionary<string, string[]>
                    {
                        ["newStatus"] = ["Es obligatorio."]
                    }));
        }

        var driverId = currentUser.DriverId;
        if (!driverId.HasValue)
        {
            return Result<OrderResponse>.Failure(
                Error.Forbidden("auth.forbidden", "El conductor no está autorizado."));
        }

        var order = await orders.GetByIdAsync(orderId, cancellationToken);
        if (order is null || order.DriverId != driverId)
        {
            return Result<OrderResponse>.Failure(
                Error.NotFound("order.not_found", "No se encontró el pedido."));
        }

        Result transitionResult;
        switch (request.NewStatus.Value)
        {
            case OrderStatus.InTransit:
                transitionResult = order.StartDelivery();
                break;
            case OrderStatus.Delivered:
                transitionResult = order.MarkAsDelivered();
                break;
            case OrderStatus.Pending:
            case OrderStatus.Assigned:
                return Result<OrderResponse>.Failure(
                    Error.Conflict(
                        "order.invalid_transition",
                        $"No se puede cambiar al estado {request.NewStatus.Value}."));
            default:
                return Result<OrderResponse>.Failure(
                    new ValidationError(
                        "El estado solicitado no es válido.",
                        new Dictionary<string, string[]>
                        {
                            ["newStatus"] = ["El estado no es válido."]
                        }));
        }

        if (transitionResult.IsFailure)
        {
            return Result<OrderResponse>.Failure(
                transitionResult.Error
                ?? throw new InvalidOperationException("A failed result must contain an error."));
        }

        var saveResult = await unitOfWork.SaveChangesAsync(cancellationToken);
        if (saveResult.IsFailure)
        {
            return Result<OrderResponse>.Failure(
                saveResult.Error
                ?? throw new InvalidOperationException("A failed result must contain an error."));
        }

        return Result<OrderResponse>.Success(order.ToResponse());
    }

    public async Task<Result<IReadOnlyList<OrderResponse>>> ListAsync(
        string? status,
        Guid? driverId,
        CancellationToken cancellationToken)
    {
        Guid? effectiveDriverId;
        if (currentUser.Role == UserRoles.Operator)
        {
            effectiveDriverId = driverId;
        }
        else if (currentUser.Role == UserRoles.Driver)
        {
            var tokenDriverId = currentUser.DriverId;
            if (!tokenDriverId.HasValue
                || (driverId.HasValue && driverId.Value != tokenDriverId.Value))
            {
                return Result<IReadOnlyList<OrderResponse>>.Failure(
                    Error.Forbidden("auth.forbidden", "No tiene autorización para consultar estos pedidos."));
            }

            effectiveDriverId = tokenDriverId;
        }
        else
        {
            return Result<IReadOnlyList<OrderResponse>>.Failure(
                Error.Forbidden("auth.forbidden", "No tiene autorización para consultar estos pedidos."));
        }

        var statusResult = OrderStatusParser.Parse(status);
        if (statusResult.IsFailure)
        {
            return Result<IReadOnlyList<OrderResponse>>.Failure(
                statusResult.Error
                ?? throw new InvalidOperationException("A failed result must contain an error."));
        }

        var matchingOrders = await orders.ListAsync(
            statusResult.Value,
            effectiveDriverId,
            cancellationToken);
        IReadOnlyList<OrderResponse> responses = matchingOrders
            .Select(order => order.ToResponse())
            .ToArray();

        return Result<IReadOnlyList<OrderResponse>>.Success(responses);
    }
}
