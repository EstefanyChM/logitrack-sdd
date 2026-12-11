using LogiTrack.Common;
using LogiTrack.Data.Entities;
using LogiTrack.Data.Repositories;
using LogiTrack.Services;
using LogiTrack.Services.Orders;
using LogiTrack.Services.Orders.Dtos;
using NSubstitute;

namespace LogiTrack.Services.Tests.Orders;

public sealed class OrderServiceListTests
{
    [Fact]
    public async Task ListAsync_OperatorWithoutFilters_ForwardsNullFilters()
    {
        var orders = Substitute.For<IOrderRepository>();
        orders.ListAsync(null, null, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<Order>>([]));
        var currentUser = CreateCurrentUser(UserRoles.Operator);
        var service = CreateService(orders, currentUser);

        var result = await service.ListAsync(null, null, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value);
        await orders.Received(1).ListAsync(null, null, CancellationToken.None);
    }

    [Fact]
    public async Task ListAsync_OperatorWithFilters_ForwardsParsedFilters()
    {
        var driverId = Guid.NewGuid();
        var orders = Substitute.For<IOrderRepository>();
        orders.ListAsync(OrderStatus.Assigned, driverId, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<Order>>([]));
        var service = CreateService(orders, CreateCurrentUser(UserRoles.Operator));

        var result = await service.ListAsync(
            "Assigned",
            driverId,
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        await orders.Received(1).ListAsync(
            OrderStatus.Assigned,
            driverId,
            CancellationToken.None);
    }

    [Fact]
    public async Task ListAsync_OperatorWithInvalidStatus_ReturnsValidationWithoutConsultingRepository()
    {
        var orders = Substitute.For<IOrderRepository>();
        var service = CreateService(orders, CreateCurrentUser(UserRoles.Operator));

        var result = await service.ListAsync("foo", null, CancellationToken.None);

        AssertStatusValidationError(result);
        await orders.DidNotReceive().ListAsync(
            Arg.Any<OrderStatus?>(),
            Arg.Any<Guid?>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ListAsync_OperatorMapsResultsAndPreservesRepositoryOrder()
    {
        var older = CreateOrder(
            "Cliente anterior",
            new DateTimeOffset(2026, 12, 8, 10, 0, 0, TimeSpan.Zero));
        var newer = CreateOrder(
            "Cliente reciente",
            new DateTimeOffset(2026, 12, 9, 10, 0, 0, TimeSpan.Zero));
        var orders = Substitute.For<IOrderRepository>();
        orders.ListAsync(null, null, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<Order>>([newer, older]));
        var service = CreateService(orders, CreateCurrentUser(UserRoles.Operator));

        var result = await service.ListAsync(null, null, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Collection(
            result.Value,
            response =>
            {
                Assert.Equal(newer.Id, response.Id);
                Assert.Equal("Cliente reciente", response.CustomerName);
                Assert.Equal("Dirección de entrega", response.DeliveryAddress);
                Assert.Equal(125.50m, response.TotalAmount);
                Assert.Equal("Pending", response.Status);
                Assert.Null(response.DriverId);
                Assert.Equal(newer.CreatedAt, response.CreatedAt);
            },
            response =>
            {
                Assert.Equal(older.Id, response.Id);
                Assert.Equal("Cliente anterior", response.CustomerName);
                Assert.Equal(older.CreatedAt, response.CreatedAt);
            });
    }

    [Fact]
    public async Task ListAsync_DriverWithoutFilterAlwaysUsesDriverIdFromToken()
    {
        var driverId = Guid.NewGuid();
        using var cancellationSource = new CancellationTokenSource();
        var cancellationToken = cancellationSource.Token;
        var orders = Substitute.For<IOrderRepository>();
        orders.ListAsync(null, driverId, cancellationToken)
            .Returns(Task.FromResult<IReadOnlyList<Order>>([]));
        var service = CreateService(
            orders,
            CreateCurrentUser(UserRoles.Driver, driverId));

        var result = await service.ListAsync(null, null, cancellationToken);

        Assert.True(result.IsSuccess);
        await orders.Received(1).ListAsync(null, driverId, cancellationToken);
    }

    [Fact]
    public async Task ListAsync_DriverWithOwnFilterSucceeds()
    {
        var driverId = Guid.NewGuid();
        var orders = Substitute.For<IOrderRepository>();
        orders.ListAsync(OrderStatus.Assigned, driverId, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<Order>>([]));
        var service = CreateService(
            orders,
            CreateCurrentUser(UserRoles.Driver, driverId));

        var result = await service.ListAsync(
            "Assigned",
            driverId,
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        await orders.Received(1).ListAsync(
            OrderStatus.Assigned,
            driverId,
            CancellationToken.None);
    }

    [Fact]
    public async Task ListAsync_DriverWithAnotherFilterReturnsForbiddenWithoutConsultingRepository()
    {
        var orders = Substitute.For<IOrderRepository>();
        var service = CreateService(
            orders,
            CreateCurrentUser(UserRoles.Driver, Guid.NewGuid()));

        var result = await service.ListAsync(
            null,
            Guid.NewGuid(),
            CancellationToken.None);

        AssertForbidden(result);
        await orders.DidNotReceive().ListAsync(
            Arg.Any<OrderStatus?>(),
            Arg.Any<Guid?>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ListAsync_DriverWithoutValidTokenDriverIdReturnsForbiddenWithoutConsultingRepository()
    {
        var orders = Substitute.For<IOrderRepository>();
        var service = CreateService(
            orders,
            CreateCurrentUser(UserRoles.Driver));

        var result = await service.ListAsync(null, null, CancellationToken.None);

        AssertForbidden(result);
        await orders.DidNotReceive().ListAsync(
            Arg.Any<OrderStatus?>(),
            Arg.Any<Guid?>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ListAsync_DriverWithoutValidTokenDriverIdAndInvalidStatusReturnsForbidden()
    {
        var orders = Substitute.For<IOrderRepository>();
        var service = CreateService(
            orders,
            CreateCurrentUser(UserRoles.Driver));

        var result = await service.ListAsync("foo", null, CancellationToken.None);

        AssertForbidden(result);
        await orders.DidNotReceive().ListAsync(
            Arg.Any<OrderStatus?>(),
            Arg.Any<Guid?>(),
            Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("Supervisor")]
    public async Task ListAsync_NonOperatorOrDriverRoleReturnsForbidden(string? role)
    {
        var orders = Substitute.For<IOrderRepository>();
        var service = CreateService(orders, CreateCurrentUser(role, Guid.NewGuid()));

        var result = await service.ListAsync(null, null, CancellationToken.None);

        AssertForbidden(result);
        await orders.DidNotReceive().ListAsync(
            Arg.Any<OrderStatus?>(),
            Arg.Any<Guid?>(),
            Arg.Any<CancellationToken>());
    }

    private static OrderService CreateService(
        IOrderRepository orders,
        ICurrentUser currentUser)
    {
        return new OrderService(
            orders,
            Substitute.For<IDriverRepository>(),
            Substitute.For<IUnitOfWork>(),
            currentUser,
            TimeProvider.System);
    }

    private static ICurrentUser CreateCurrentUser(string? role, Guid? driverId = null)
    {
        var currentUser = Substitute.For<ICurrentUser>();
        currentUser.Role.Returns(role);
        currentUser.DriverId.Returns(driverId);
        return currentUser;
    }

    private static Order CreateOrder(string customerName, DateTimeOffset createdAt)
    {
        var result = Order.Create(customerName, "Dirección de entrega", 125.50m, createdAt);
        Assert.True(result.IsSuccess);
        return result.Value;
    }

    private static void AssertForbidden(Result<IReadOnlyList<OrderResponse>> result)
    {
        Assert.True(result.IsFailure);
        Assert.NotNull(result.Error);
        Assert.Equal("auth.forbidden", result.Error.Code);
        Assert.Equal(ErrorType.Forbidden, result.Error.Type);
    }

    private static void AssertStatusValidationError(
        Result<IReadOnlyList<OrderResponse>> result)
    {
        Assert.True(result.IsFailure);
        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal("validation.failed", error.Code);
        Assert.Equal(ErrorType.Validation, error.Type);
        Assert.Contains("status", error.Errors.Keys);
    }
}
