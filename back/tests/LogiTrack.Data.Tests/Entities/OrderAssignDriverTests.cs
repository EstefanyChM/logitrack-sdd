using System.Reflection;
using LogiTrack.Common;
using LogiTrack.Data.Entities;

namespace LogiTrack.Data.Tests.Entities;

public sealed class OrderAssignDriverTests
{
    [Fact]
    public void AssignDriver_WhenPendingAndDriverActive_AssignsDriver()
    {
        var order = CreateOrder();
        var driver = Driver.Create("Carlos Quispe", true);

        var result = order.AssignDriver(driver);

        Assert.True(result.IsSuccess);
        Assert.Equal(OrderStatus.Assigned, order.Status);
        Assert.Equal(driver.Id, order.DriverId);
    }

    [Fact]
    public void AssignDriver_WhenAssignedAndAnotherDriverActive_Reassigns()
    {
        var order = CreateOrder();
        var previousDriver = Driver.Create("Carlos Quispe", true);
        var newDriver = Driver.Create("Marta Rojas", true);
        Assert.True(order.AssignDriver(previousDriver).IsSuccess);

        var result = order.AssignDriver(newDriver);

        Assert.True(result.IsSuccess);
        Assert.Equal(OrderStatus.Assigned, order.Status);
        Assert.Equal(newDriver.Id, order.DriverId);
    }

    [Fact]
    public void AssignDriver_WhenAssignedToSameDriver_SucceedsWithoutChanges()
    {
        var order = CreateOrder();
        var driver = Driver.Create("Carlos Quispe", true);
        Assert.True(order.AssignDriver(driver).IsSuccess);
        var initialDriverId = order.DriverId;
        var initialStatus = order.Status;

        var result = order.AssignDriver(driver);

        Assert.True(result.IsSuccess);
        Assert.Equal(initialStatus, order.Status);
        Assert.Equal(initialDriverId, order.DriverId);
    }

    [Fact]
    public void AssignDriver_WhenDriverInactive_ReturnsInactiveConflictWithoutChanges()
    {
        var order = CreateOrder();
        var inactiveDriver = Driver.Create("Marta Rojas", false);

        var result = order.AssignDriver(inactiveDriver);

        AssertConflict(result, "driver.inactive");
        Assert.Equal(OrderStatus.Pending, order.Status);
        Assert.Null(order.DriverId);
    }

    [Fact]
    public void AssignDriver_WhenInTransitAndDriverActive_ReturnsNotAllowedConflict()
    {
        var (order, previousDriver) = CreateInTransitOrder();
        var newDriver = Driver.Create("Marta Rojas", true);

        var result = order.AssignDriver(newDriver);

        AssertConflict(result, "order.assign_not_allowed");
        Assert.Equal(OrderStatus.InTransit, order.Status);
        Assert.Equal(previousDriver.Id, order.DriverId);
    }

    [Fact]
    public void AssignDriver_WhenDelivered_ReturnsNotAllowedConflict()
    {
        var order = CreateOrder();
        var previousDriver = Driver.Create("Carlos Quispe", true);
        Assert.True(order.AssignDriver(previousDriver).IsSuccess);
        SetStatus(order, OrderStatus.Delivered);
        var newDriver = Driver.Create("Marta Rojas", true);

        var result = order.AssignDriver(newDriver);

        AssertConflict(result, "order.assign_not_allowed");
        Assert.Equal(OrderStatus.Delivered, order.Status);
        Assert.Equal(previousDriver.Id, order.DriverId);
    }

    [Fact]
    public void AssignDriver_WhenInTransitAndDriverInactive_ReturnsStateConflictFirst()
    {
        var (order, previousDriver) = CreateInTransitOrder();
        var inactiveDriver = Driver.Create("Marta Rojas", false);

        var result = order.AssignDriver(inactiveDriver);

        AssertConflict(result, "order.assign_not_allowed");
        Assert.Equal(OrderStatus.InTransit, order.Status);
        Assert.Equal(previousDriver.Id, order.DriverId);
    }

    [Fact]
    public void AssignDriver_WhenDriverIsNull_ThrowsArgumentNullException()
    {
        var order = CreateOrder();

        Assert.Throws<ArgumentNullException>(() => order.AssignDriver(null!));
    }

    private static Order CreateOrder() =>
        Order.Create("Order customer", "Delivery address", 10m, DateTimeOffset.UtcNow).Value;

    private static (Order Order, Driver Driver) CreateInTransitOrder()
    {
        var order = CreateOrder();
        var driver = Driver.Create("Carlos Quispe", true);
        Assert.True(order.AssignDriver(driver).IsSuccess);
        SetStatus(order, OrderStatus.InTransit);
        return (order, driver);
    }

    private static void SetStatus(Order order, OrderStatus status)
    {
        var setter = typeof(Order)
            .GetProperty(nameof(Order.Status), BindingFlags.Instance | BindingFlags.Public)!
            .GetSetMethod(nonPublic: true)!;
        setter.Invoke(order, [status]);
    }

    private static void AssertConflict(Result result, string code)
    {
        Assert.True(result.IsFailure);
        var error = Assert.IsType<Error>(result.Error);
        Assert.Equal(ErrorType.Conflict, error.Type);
        Assert.Equal(code, error.Code);
    }
}
