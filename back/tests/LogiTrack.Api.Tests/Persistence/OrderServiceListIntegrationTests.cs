using LogiTrack.Data.Entities;
using LogiTrack.Data.Repositories;
using LogiTrack.Services;
using LogiTrack.Services.Orders;

namespace LogiTrack.Api.Tests.Persistence;

public sealed class OrderServiceListIntegrationTests(PostgreSqlFixture fixture)
    : IClassFixture<PostgreSqlFixture>
{
    [Fact]
    public async Task ListAsync_DriverSeesOnlyOrdersAssignedToTheirDriver()
    {
        await fixture.ClearDataAsync();
        var driverA = Driver.Create(Guid.NewGuid(), "Conductor A", true);
        var driverB = Driver.Create(Guid.NewGuid(), "Conductor B", true);
        var driverAOrder = CreateAssignedOrder("Pedido A", driverA, 10);
        var secondDriverAOrder = CreateAssignedOrder("Pedido A2", driverA, 12);
        var driverBOrder = CreateAssignedOrder("Pedido B", driverB, 11);

        await using (var writeContext = fixture.CreateDbContext())
        {
            writeContext.Drivers.AddRange(driverA, driverB);
            writeContext.Orders.AddRange(driverAOrder, secondDriverAOrder, driverBOrder);
            await writeContext.SaveChangesAsync();
        }

        await using var readContext = fixture.CreateDbContext();
        var service = new OrderService(
            new OrderRepository(readContext),
            new DriverRepository(readContext),
            new UnitOfWork(readContext),
            new FixedCurrentUser(UserRoles.Driver, driverA.Id),
            TimeProvider.System);

        var result = await service.ListAsync(null, null, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(
            new[] { secondDriverAOrder.Id, driverAOrder.Id },
            result.Value.Select(order => order.Id));
        Assert.DoesNotContain(result.Value, order => order.DriverId == driverB.Id);
    }

    private static Order CreateAssignedOrder(string customerName, Driver driver, int day)
    {
        var creationResult = Order.Create(
            customerName,
            "Dirección de entrega",
            125.50m,
            new DateTimeOffset(2026, 12, day, 10, 0, 0, TimeSpan.Zero));
        Assert.True(creationResult.IsSuccess);
        var order = creationResult.Value;
        Assert.True(order.AssignDriver(driver).IsSuccess);
        return order;
    }

    private sealed class FixedCurrentUser(string? role, Guid? driverId) : ICurrentUser
    {
        public string? Role { get; } = role;

        public Guid? DriverId { get; } = driverId;
    }
}
