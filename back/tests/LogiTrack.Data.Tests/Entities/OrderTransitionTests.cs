using LogiTrack.Common;
using LogiTrack.Data.Entities;

namespace LogiTrack.Data.Tests.Entities;

public sealed class OrderTransitionTests
{
    [Fact]
    public void StartDelivery_WhenAssigned_ChangesStatusToInTransit()
    {
        var order = CreateAssignedOrder();

        var result = order.StartDelivery();

        Assert.True(result.IsSuccess);
        Assert.Equal(OrderStatus.InTransit, order.Status);
    }

    [Fact]
    public void StartDelivery_WhenPending_ReturnsConflictWithoutChangingStatus()
    {
        AssertInvalidTransition(CreateOrder(), order => order.StartDelivery(), OrderStatus.Pending);
    }

    [Fact]
    public void StartDelivery_WhenAlreadyInTransit_ReturnsConflictWithoutChangingStatus()
    {
        AssertInvalidTransition(
            CreateInTransitOrder(),
            order => order.StartDelivery(),
            OrderStatus.InTransit);
    }

    [Fact]
    public void StartDelivery_WhenDelivered_ReturnsConflictWithoutChangingStatus()
    {
        AssertInvalidTransition(
            CreateDeliveredOrder(),
            order => order.StartDelivery(),
            OrderStatus.Delivered);
    }

    [Fact]
    public void MarkAsDelivered_WhenInTransit_ChangesStatusToDelivered()
    {
        var order = CreateInTransitOrder();

        var result = order.MarkAsDelivered();

        Assert.True(result.IsSuccess);
        Assert.Equal(OrderStatus.Delivered, order.Status);
    }

    [Fact]
    public void MarkAsDelivered_WhenPending_ReturnsConflictWithoutChangingStatus()
    {
        AssertInvalidTransition(CreateOrder(), order => order.MarkAsDelivered(), OrderStatus.Pending);
    }

    [Fact]
    public void MarkAsDelivered_WhenAssigned_ReturnsConflictWithoutChangingStatus()
    {
        AssertInvalidTransition(
            CreateAssignedOrder(),
            order => order.MarkAsDelivered(),
            OrderStatus.Assigned);
    }

    [Fact]
    public void MarkAsDelivered_WhenAlreadyDelivered_ReturnsConflictWithoutChangingStatus()
    {
        AssertInvalidTransition(
            CreateDeliveredOrder(),
            order => order.MarkAsDelivered(),
            OrderStatus.Delivered);
    }

    private static Order CreateOrder()
    {
        return Order.Create(
            "Cliente",
            "Dirección",
            10m,
            DateTimeOffset.UtcNow).Value;
    }

    private static Order CreateAssignedOrder()
    {
        var order = CreateOrder();
        var driver = Driver.Create("Conductor", true);
        Assert.True(order.AssignDriver(driver).IsSuccess);
        return order;
    }

    private static Order CreateInTransitOrder()
    {
        var order = CreateAssignedOrder();
        Assert.True(order.StartDelivery().IsSuccess);
        return order;
    }

    private static Order CreateDeliveredOrder()
    {
        var order = CreateInTransitOrder();
        Assert.True(order.MarkAsDelivered().IsSuccess);
        return order;
    }

    private static void AssertInvalidTransition(
        Order order,
        Func<Order, Result> transition,
        OrderStatus originalStatus)
    {
        var result = transition(order);

        Assert.True(result.IsFailure);
        var error = Assert.IsType<Error>(result.Error);
        Assert.Equal("order.invalid_transition", error.Code);
        Assert.Equal(ErrorType.Conflict, error.Type);
        Assert.Equal(originalStatus, order.Status);
    }
}
