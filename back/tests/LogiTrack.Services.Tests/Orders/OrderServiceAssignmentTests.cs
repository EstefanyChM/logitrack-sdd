using LogiTrack.Common;
using LogiTrack.Data.Entities;
using LogiTrack.Data.Repositories;
using LogiTrack.Services.Orders;
using LogiTrack.Services.Orders.Dtos;
using NSubstitute;

namespace LogiTrack.Services.Tests.Orders;

public sealed class OrderServiceAssignmentTests
{
    private static readonly DateTimeOffset CreatedAt =
        new(2026, 12, 9, 18, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task AssignAsync_WithNullDriverId_ReturnsValidationErrorWithoutConsultingRepositories()
    {
        var orders = Substitute.For<IOrderRepository>();
        var drivers = Substitute.For<IDriverRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();
        var service = CreateService(orders, drivers, unitOfWork);

        var result = await service.AssignAsync(
            Guid.NewGuid(),
            new AssignDriverRequest(null),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal("validation.failed", error.Code);
        Assert.Equal(ErrorType.Validation, error.Type);
        Assert.Contains("driverId", error.Errors.Keys);
        await orders.DidNotReceive().GetByIdAsync(
            Arg.Any<Guid>(),
            Arg.Any<CancellationToken>());
        await orders.DidNotReceive().AddAsync(
            Arg.Any<Order>(),
            Arg.Any<CancellationToken>());
        await orders.DidNotReceive().ListAsync(
            Arg.Any<OrderStatus?>(),
            Arg.Any<Guid?>(),
            Arg.Any<CancellationToken>());
        await drivers.DidNotReceive().GetByIdAsync(
            Arg.Any<Guid>(),
            Arg.Any<CancellationToken>());
        await drivers.DidNotReceive().ListAsync(
            Arg.Any<bool?>(),
            Arg.Any<CancellationToken>());
        await unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AssignAsync_WithMissingOrder_ReturnsNotFoundWithoutLookingUpDriverOrSaving()
    {
        var orderId = Guid.NewGuid();
        using var cancellationSource = new CancellationTokenSource();
        var cancellationToken = cancellationSource.Token;
        var orders = Substitute.For<IOrderRepository>();
        orders.GetByIdAsync(orderId, cancellationToken).Returns((Order?)null);
        var drivers = Substitute.For<IDriverRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();
        var service = CreateService(orders, drivers, unitOfWork);

        var result = await service.AssignAsync(
            orderId,
            new AssignDriverRequest(Guid.NewGuid()),
            cancellationToken);

        AssertFailure(result, "order.not_found", ErrorType.NotFound);
        await orders.Received(1).GetByIdAsync(orderId, cancellationToken);
        await drivers.DidNotReceive().GetByIdAsync(
            Arg.Any<Guid>(),
            Arg.Any<CancellationToken>());
        await unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AssignAsync_WithMissingDriver_ReturnsNotFoundWithoutSaving()
    {
        var orderId = Guid.NewGuid();
        var driverId = Guid.NewGuid();
        using var cancellationSource = new CancellationTokenSource();
        var cancellationToken = cancellationSource.Token;
        var order = CreateOrder();
        var orders = Substitute.For<IOrderRepository>();
        orders.GetByIdAsync(orderId, cancellationToken).Returns(order);
        var drivers = Substitute.For<IDriverRepository>();
        drivers.GetByIdAsync(driverId, cancellationToken).Returns((Driver?)null);
        var unitOfWork = Substitute.For<IUnitOfWork>();
        var service = CreateService(orders, drivers, unitOfWork);

        var result = await service.AssignAsync(
            orderId,
            new AssignDriverRequest(driverId),
            cancellationToken);

        AssertFailure(result, "driver.not_found", ErrorType.NotFound);
        await orders.Received(1).GetByIdAsync(orderId, cancellationToken);
        await drivers.Received(1).GetByIdAsync(driverId, cancellationToken);
        await unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AssignAsync_WithInactiveDriverForwardsConflictAndDoesNotMutateOrSave()
    {
        var orderId = Guid.NewGuid();
        var driver = CreateDriver(isActive: false);
        var order = CreateOrder();
        var orders = Substitute.For<IOrderRepository>();
        orders.GetByIdAsync(orderId, Arg.Any<CancellationToken>()).Returns(order);
        var drivers = Substitute.For<IDriverRepository>();
        drivers.GetByIdAsync(driver.Id, Arg.Any<CancellationToken>()).Returns(driver);
        var unitOfWork = Substitute.For<IUnitOfWork>();
        var service = CreateService(orders, drivers, unitOfWork);

        var result = await service.AssignAsync(
            orderId,
            new AssignDriverRequest(driver.Id),
            CancellationToken.None);

        AssertFailure(result, "driver.inactive", ErrorType.Conflict);
        Assert.Equal(OrderStatus.Pending, order.Status);
        Assert.Null(order.DriverId);
        await unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AssignAsync_WithActiveDriverMapsResponseSavesOnceAndForwardsCancellation()
    {
        var orderId = Guid.NewGuid();
        var driver = CreateDriver(isActive: true);
        var order = CreateOrder();
        using var cancellationSource = new CancellationTokenSource();
        var cancellationToken = cancellationSource.Token;
        var orders = Substitute.For<IOrderRepository>();
        orders.GetByIdAsync(orderId, cancellationToken).Returns(order);
        var drivers = Substitute.For<IDriverRepository>();
        drivers.GetByIdAsync(driver.Id, cancellationToken).Returns(driver);
        var unitOfWork = Substitute.For<IUnitOfWork>();
        unitOfWork.SaveChangesAsync(cancellationToken)
            .Returns(Task.FromResult(Result.Success()));
        var service = CreateService(orders, drivers, unitOfWork);

        var result = await service.AssignAsync(
            orderId,
            new AssignDriverRequest(driver.Id),
            cancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(order.Id, result.Value.Id);
        Assert.Equal("Cliente", result.Value.CustomerName);
        Assert.Equal("Av. Central 123", result.Value.DeliveryAddress);
        Assert.Equal(125.50m, result.Value.TotalAmount);
        Assert.Equal("Assigned", result.Value.Status);
        Assert.Equal(driver.Id, result.Value.DriverId);
        Assert.Equal(CreatedAt, result.Value.CreatedAt);
        await orders.Received(1).GetByIdAsync(orderId, cancellationToken);
        await drivers.Received(1).GetByIdAsync(driver.Id, cancellationToken);
        await unitOfWork.Received(1).SaveChangesAsync(cancellationToken);

        Received.InOrder(() =>
        {
            _ = orders.GetByIdAsync(orderId, cancellationToken);
            _ = drivers.GetByIdAsync(driver.Id, cancellationToken);
            _ = unitOfWork.SaveChangesAsync(cancellationToken);
        });
    }

    [Fact]
    public async Task AssignAsync_WhenSaveReturnsFailure_PropagatesConflict()
    {
        var orderId = Guid.NewGuid();
        var driver = CreateDriver(isActive: true);
        var order = CreateOrder();
        var orders = Substitute.For<IOrderRepository>();
        orders.GetByIdAsync(orderId, Arg.Any<CancellationToken>()).Returns(order);
        var drivers = Substitute.For<IDriverRepository>();
        drivers.GetByIdAsync(driver.Id, Arg.Any<CancellationToken>()).Returns(driver);
        var unitOfWork = Substitute.For<IUnitOfWork>();
        unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(
                Result.Failure(Error.Conflict("order.concurrency_conflict", "Conflicto."))));
        var service = CreateService(orders, drivers, unitOfWork);

        var result = await service.AssignAsync(
            orderId,
            new AssignDriverRequest(driver.Id),
            CancellationToken.None);

        AssertFailure(result, "order.concurrency_conflict", ErrorType.Conflict);
        await unitOfWork.Received(1).SaveChangesAsync(CancellationToken.None);
    }

    private static OrderService CreateService(
        IOrderRepository orders,
        IDriverRepository drivers,
        IUnitOfWork unitOfWork)
    {
        return new OrderService(
            orders,
            drivers,
            unitOfWork,
            Substitute.For<ICurrentUser>(),
            TimeProvider.System);
    }

    private static Order CreateOrder()
    {
        var result = Order.Create("Cliente", "Av. Central 123", 125.50m, CreatedAt);
        Assert.True(result.IsSuccess);
        return result.Value;
    }

    private static Driver CreateDriver(bool isActive)
    {
        return Driver.Create("Carlos Quispe", isActive);
    }

    private static void AssertFailure(
        Result<OrderResponse> result,
        string expectedCode,
        ErrorType expectedType)
    {
        Assert.True(result.IsFailure);
        Assert.NotNull(result.Error);
        Assert.Equal(expectedCode, result.Error.Code);
        Assert.Equal(expectedType, result.Error.Type);
    }
}
