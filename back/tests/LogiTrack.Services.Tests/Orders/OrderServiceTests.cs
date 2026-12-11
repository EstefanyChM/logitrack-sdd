using LogiTrack.Common;
using LogiTrack.Data.Entities;
using LogiTrack.Data.Repositories;
using LogiTrack.Services.Orders;
using LogiTrack.Services.Orders.Dtos;
using NSubstitute;

namespace LogiTrack.Services.Tests.Orders;

public sealed class OrderServiceTests
{
    private static readonly DateTimeOffset FixedUtcNow =
        new(2026, 12, 9, 18, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task CreateAsync_WithValidRequest_MapsAndPersistsOrderOnce()
    {
        var orders = Substitute.For<IOrderRepository>();
        var drivers = Substitute.For<IDriverRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();
        orders.AddAsync(Arg.Any<Order>(), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);
        unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(Result.Success()));

        var service = new OrderService(
            orders,
            drivers,
            unitOfWork,
            Substitute.For<ICurrentUser>(),
            new FixedTimeProvider(FixedUtcNow));
        var result = await service.CreateAsync(
            new CreateOrderRequest("  Carlos Quispe  ", "  Av. Central 123  ", 125.50m),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        var response = result.Value;
        Assert.NotEqual(Guid.Empty, response.Id);
        Assert.Equal("Carlos Quispe", response.CustomerName);
        Assert.Equal("Av. Central 123", response.DeliveryAddress);
        Assert.Equal(125.50m, response.TotalAmount);
        Assert.Equal("Pending", response.Status);
        Assert.Null(response.DriverId);
        Assert.Equal(FixedUtcNow, response.CreatedAt);

        await orders.Received(1).AddAsync(
            Arg.Is<Order>(order =>
                order.Id == response.Id
                && order.CustomerName == response.CustomerName
                && order.DeliveryAddress == response.DeliveryAddress
                && order.TotalAmount == response.TotalAmount
                && order.Status.ToString() == response.Status
                && order.DriverId == response.DriverId
                && order.CreatedAt == response.CreatedAt),
            CancellationToken.None);
        await unitOfWork.Received(1).SaveChangesAsync(CancellationToken.None);
    }

    [Fact]
    public async Task CreateAsync_WithInvalidRequest_ReturnsValidationErrorWithoutPersistence()
    {
        var orders = Substitute.For<IOrderRepository>();
        var drivers = Substitute.For<IDriverRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();
        var service = new OrderService(
            orders,
            drivers,
            unitOfWork,
            Substitute.For<ICurrentUser>(),
            new FixedTimeProvider(FixedUtcNow));

        var result = await service.CreateAsync(
            new CreateOrderRequest("", "Av. Central 123", 125.50m),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Contains("customerName", error.Errors.Keys);
        await orders.DidNotReceive().AddAsync(
            Arg.Any<Order>(),
            Arg.Any<CancellationToken>());
        await unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateAsync_WhenSaveReturnsFailure_PropagatesConflict()
    {
        var orders = Substitute.For<IOrderRepository>();
        orders.AddAsync(Arg.Any<Order>(), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);
        var drivers = Substitute.For<IDriverRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();
        var conflict = Error.Conflict("order.concurrency_conflict", "Conflicto.");
        unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(Result.Failure(conflict)));
        var service = new OrderService(
            orders,
            drivers,
            unitOfWork,
            Substitute.For<ICurrentUser>(),
            new FixedTimeProvider(FixedUtcNow));

        var result = await service.CreateAsync(
            new CreateOrderRequest("Carlos Quispe", "Av. Central 123", 125.50m),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("order.concurrency_conflict", result.Error?.Code);
        Assert.Equal(ErrorType.Conflict, result.Error?.Type);
        await unitOfWork.Received(1).SaveChangesAsync(CancellationToken.None);
    }

    [Fact]
    public async Task CreateAsync_ForwardsCancellationTokenToPersistence()
    {
        var orders = Substitute.For<IOrderRepository>();
        var drivers = Substitute.For<IDriverRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();
        orders.AddAsync(Arg.Any<Order>(), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);
        unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(Result.Success()));

        using var cancellationSource = new CancellationTokenSource();
        var cancellationToken = cancellationSource.Token;
        var service = new OrderService(
            orders,
            drivers,
            unitOfWork,
            Substitute.For<ICurrentUser>(),
            new FixedTimeProvider(FixedUtcNow));

        var result = await service.CreateAsync(
            new CreateOrderRequest("Carlos Quispe", "Av. Central 123", 125.50m),
            cancellationToken);

        Assert.True(result.IsSuccess);
        await orders.Received(1).AddAsync(Arg.Any<Order>(), cancellationToken);
        await unitOfWork.Received(1).SaveChangesAsync(cancellationToken);
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
