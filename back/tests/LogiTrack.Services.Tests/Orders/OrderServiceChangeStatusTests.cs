using LogiTrack.Common;
using LogiTrack.Data.Entities;
using LogiTrack.Data.Repositories;
using LogiTrack.Services;
using LogiTrack.Services.Orders;
using LogiTrack.Services.Orders.Dtos;
using NSubstitute;

namespace LogiTrack.Services.Tests.Orders;

public sealed class OrderServiceChangeStatusTests
{
    [Fact]
    public async Task ChangeStatusAsync_WithNullNewStatus_ReturnsValidationBeforeCheckingUserOrRepositories()
    {
        var orders = Substitute.For<IOrderRepository>();
        var drivers = Substitute.For<IDriverRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();
        var currentUser = Substitute.For<ICurrentUser>();
        var service = CreateService(orders, drivers, unitOfWork, currentUser);

        var result = await service.ChangeStatusAsync(
            Guid.NewGuid(),
            new ChangeOrderStatusRequest(null),
            CancellationToken.None);

        AssertValidationError(result, "newStatus");
        await orders.DidNotReceive().GetByIdAsync(
            Arg.Any<Guid>(),
            Arg.Any<CancellationToken>());
        await unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ChangeStatusAsync_WithoutCurrentDriver_ReturnsForbiddenWithoutConsultingRepositories()
    {
        var orders = Substitute.For<IOrderRepository>();
        var drivers = Substitute.For<IDriverRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();
        var currentUser = Substitute.For<ICurrentUser>();
        currentUser.DriverId.Returns((Guid?)null);
        var service = CreateService(orders, drivers, unitOfWork, currentUser);

        var result = await service.ChangeStatusAsync(
            Guid.NewGuid(),
            new ChangeOrderStatusRequest(OrderStatus.InTransit),
            CancellationToken.None);

        AssertFailure(result, "auth.forbidden", ErrorType.Forbidden);
        await orders.DidNotReceive().GetByIdAsync(
            Arg.Any<Guid>(),
            Arg.Any<CancellationToken>());
        await drivers.DidNotReceive().GetByIdAsync(
            Arg.Any<Guid>(),
            Arg.Any<CancellationToken>());
        await unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ChangeStatusAsync_WithMissingOrder_ReturnsNotFound()
    {
        var orderId = Guid.NewGuid();
        var driver = CreateDriver();
        var orders = Substitute.For<IOrderRepository>();
        orders.GetByIdAsync(orderId, Arg.Any<CancellationToken>()).Returns((Order?)null);
        var drivers = Substitute.For<IDriverRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();
        var currentUser = CreateCurrentUser(driver.Id);
        var service = CreateService(orders, drivers, unitOfWork, currentUser);

        var result = await service.ChangeStatusAsync(
            orderId,
            new ChangeOrderStatusRequest(OrderStatus.InTransit),
            CancellationToken.None);

        AssertFailure(result, "order.not_found", ErrorType.NotFound);
        await unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ChangeStatusAsync_WithPendingOrderWithoutDriver_ReturnsNotFound()
    {
        var driver = CreateDriver();
        var order = CreateOrderInStatus(OrderStatus.Pending, driver);
        var orders = Substitute.For<IOrderRepository>();
        orders.GetByIdAsync(order.Id, Arg.Any<CancellationToken>()).Returns(order);
        var drivers = Substitute.For<IDriverRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();
        var service = CreateService(orders, drivers, unitOfWork, CreateCurrentUser(driver.Id));

        var result = await service.ChangeStatusAsync(
            order.Id,
            new ChangeOrderStatusRequest(OrderStatus.InTransit),
            CancellationToken.None);

        AssertFailure(result, "order.not_found", ErrorType.NotFound);
        Assert.Equal(OrderStatus.Pending, order.Status);
        Assert.Null(order.DriverId);
        await unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ChangeStatusAsync_WithAnotherDriversOrder_ReturnsNotFoundWithoutChangingIt()
    {
        var orderDriver = CreateDriver();
        var currentDriver = CreateDriver();
        var order = CreateOrderInStatus(OrderStatus.Assigned, orderDriver);
        var orders = Substitute.For<IOrderRepository>();
        orders.GetByIdAsync(order.Id, Arg.Any<CancellationToken>()).Returns(order);
        var drivers = Substitute.For<IDriverRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();
        unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(Result.Success()));
        var service = CreateService(
            orders,
            drivers,
            unitOfWork,
            CreateCurrentUser(currentDriver.Id));

        var result = await service.ChangeStatusAsync(
            order.Id,
            new ChangeOrderStatusRequest(OrderStatus.InTransit),
            CancellationToken.None);

        AssertFailure(result, "order.not_found", ErrorType.NotFound);
        Assert.Equal(OrderStatus.Assigned, order.Status);
        Assert.Equal(orderDriver.Id, order.DriverId);
        await unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(OrderStatus.Assigned, OrderStatus.Pending)]
    [InlineData(OrderStatus.Assigned, OrderStatus.Assigned)]
    [InlineData(OrderStatus.Assigned, OrderStatus.InTransit)]
    [InlineData(OrderStatus.Assigned, OrderStatus.Delivered)]
    [InlineData(OrderStatus.InTransit, OrderStatus.Pending)]
    [InlineData(OrderStatus.InTransit, OrderStatus.Assigned)]
    [InlineData(OrderStatus.InTransit, OrderStatus.InTransit)]
    [InlineData(OrderStatus.InTransit, OrderStatus.Delivered)]
    [InlineData(OrderStatus.Delivered, OrderStatus.Pending)]
    [InlineData(OrderStatus.Delivered, OrderStatus.Assigned)]
    [InlineData(OrderStatus.Delivered, OrderStatus.InTransit)]
    [InlineData(OrderStatus.Delivered, OrderStatus.Delivered)]
    public async Task ChangeStatusAsync_AppliesStatusTransitionMatrix(
        OrderStatus originalStatus,
        OrderStatus requestedStatus)
    {
        var driver = CreateDriver();
        var order = CreateOrderInStatus(originalStatus, driver);
        var orders = Substitute.For<IOrderRepository>();
        orders.GetByIdAsync(order.Id, Arg.Any<CancellationToken>()).Returns(order);
        var drivers = Substitute.For<IDriverRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();
        unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(Result.Success()));
        var service = CreateService(orders, drivers, unitOfWork, CreateCurrentUser(driver.Id));
        using var cancellationSource = new CancellationTokenSource();
        var cancellationToken = cancellationSource.Token;
        var isValidTransition =
            (originalStatus == OrderStatus.Assigned && requestedStatus == OrderStatus.InTransit)
            || (originalStatus == OrderStatus.InTransit && requestedStatus == OrderStatus.Delivered);

        var result = await service.ChangeStatusAsync(
            order.Id,
            new ChangeOrderStatusRequest(requestedStatus),
            cancellationToken);

        if (isValidTransition)
        {
            Assert.True(result.IsSuccess);
            Assert.Equal(requestedStatus.ToString(), result.Value.Status);
            Assert.Equal(driver.Id, result.Value.DriverId);
            Assert.Equal(requestedStatus, order.Status);
            await unitOfWork.Received(1).SaveChangesAsync(cancellationToken);
        }
        else
        {
            AssertFailure(result, "order.invalid_transition", ErrorType.Conflict);
            Assert.Equal(originalStatus, order.Status);
            await unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
        }

        await orders.Received(1).GetByIdAsync(order.Id, cancellationToken);
    }

    [Fact]
    public async Task ChangeStatusAsync_WithUndefinedEnum_ReturnsValidationErrorWithoutSaving()
    {
        var driver = CreateDriver();
        var order = CreateOrderInStatus(OrderStatus.Assigned, driver);
        var orders = Substitute.For<IOrderRepository>();
        orders.GetByIdAsync(order.Id, Arg.Any<CancellationToken>()).Returns(order);
        var drivers = Substitute.For<IDriverRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();
        var service = CreateService(orders, drivers, unitOfWork, CreateCurrentUser(driver.Id));

        var result = await service.ChangeStatusAsync(
            order.Id,
            new ChangeOrderStatusRequest((OrderStatus)99),
            CancellationToken.None);

        AssertValidationError(result, "newStatus");
        Assert.Equal(OrderStatus.Assigned, order.Status);
        await unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ChangeStatusAsync_WhenSaveReturnsFailure_PropagatesConflict()
    {
        var driver = CreateDriver();
        var order = CreateOrderInStatus(OrderStatus.Assigned, driver);
        var orders = Substitute.For<IOrderRepository>();
        orders.GetByIdAsync(order.Id, Arg.Any<CancellationToken>()).Returns(order);
        var drivers = Substitute.For<IDriverRepository>();
        var unitOfWork = Substitute.For<IUnitOfWork>();
        unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(
                Result.Failure(Error.Conflict("order.concurrency_conflict", "Conflicto."))));
        var service = CreateService(orders, drivers, unitOfWork, CreateCurrentUser(driver.Id));

        var result = await service.ChangeStatusAsync(
            order.Id,
            new ChangeOrderStatusRequest(OrderStatus.InTransit),
            CancellationToken.None);

        AssertFailure(result, "order.concurrency_conflict", ErrorType.Conflict);
        await unitOfWork.Received(1).SaveChangesAsync(CancellationToken.None);
    }

    private static OrderService CreateService(
        IOrderRepository orders,
        IDriverRepository drivers,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser)
    {
        return new OrderService(orders, drivers, unitOfWork, currentUser, TimeProvider.System);
    }

    private static ICurrentUser CreateCurrentUser(Guid driverId)
    {
        var currentUser = Substitute.For<ICurrentUser>();
        currentUser.DriverId.Returns(driverId);
        return currentUser;
    }

    private static Driver CreateDriver()
    {
        return Driver.Create("Conductor", true);
    }

    private static Order CreateOrderInStatus(OrderStatus status, Driver driver)
    {
        var orderResult = Order.Create(
            "Cliente",
            "Dirección",
            10m,
            new DateTimeOffset(2026, 12, 10, 10, 0, 0, TimeSpan.Zero));
        Assert.True(orderResult.IsSuccess);
        var order = orderResult.Value;

        if (status != OrderStatus.Pending)
        {
            Assert.True(order.AssignDriver(driver).IsSuccess);
        }

        if (status is OrderStatus.InTransit or OrderStatus.Delivered)
        {
            Assert.True(order.StartDelivery().IsSuccess);
        }

        if (status == OrderStatus.Delivered)
        {
            Assert.True(order.MarkAsDelivered().IsSuccess);
        }

        return order;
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

    private static void AssertValidationError(
        Result<OrderResponse> result,
        string field)
    {
        Assert.True(result.IsFailure);
        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal("validation.failed", error.Code);
        Assert.Equal(ErrorType.Validation, error.Type);
        Assert.Contains(field, error.Errors.Keys);
    }
}
