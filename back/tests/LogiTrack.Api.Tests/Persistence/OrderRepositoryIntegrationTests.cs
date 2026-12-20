using LogiTrack.Data.Entities;
using LogiTrack.Data.Repositories;
using Microsoft.EntityFrameworkCore;

namespace LogiTrack.Api.Tests.Persistence;

public sealed class OrderRepositoryIntegrationTests(PostgreSqlFixture fixture)
    : IClassFixture<PostgreSqlFixture>
{
    [Fact]
    public async Task AddAndSave_persistsOrderAndReadsItWithNewContext()
    {
        await fixture.ClearDataAsync();
        var createdAt = new DateTimeOffset(2026, 12, 1, 10, 30, 0, TimeSpan.Zero);
        var created = Order.Create("Cliente", "Dirección de entrega", 125.50m, createdAt);
        Assert.True(created.IsSuccess);
        var order = created.Value;

        await using (var dbContext = fixture.CreateDbContext())
        {
            var repository = new OrderRepository(dbContext);
            var unitOfWork = new UnitOfWork(dbContext);

            await repository.AddAsync(order, CancellationToken.None);
            await unitOfWork.SaveChangesAsync(CancellationToken.None);
        }

        await using var readContext = fixture.CreateDbContext();
        var persisted = await new OrderRepository(readContext)
            .GetByIdAsync(order.Id, CancellationToken.None);

        Assert.NotNull(persisted);
        Assert.Equal(order.Id, persisted.Id);
        Assert.Equal("Cliente", persisted.CustomerName);
        Assert.Equal("Dirección de entrega", persisted.DeliveryAddress);
        Assert.Equal(125.50m, persisted.TotalAmount);
        Assert.Equal(OrderStatus.Pending, persisted.Status);
        Assert.Null(persisted.DriverId);
        Assert.Equal(createdAt, persisted.CreatedAt);
        Assert.NotEqual(0u, persisted.Version);
        Assert.Equal(EntityState.Unchanged, readContext.Entry(persisted).State);
    }

    [Fact]
    public async Task ListAsync_ordersByCreatedAtDescending()
    {
        await fixture.ClearDataAsync();
        var dates = new[]
        {
            new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 12, 2, 10, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 12, 3, 10, 0, 0, TimeSpan.Zero)
        };
        var orders = dates
            .Select((date, index) => CreateOrder($"Cliente {index}", date))
            .ToArray();

        await using (var dbContext = fixture.CreateDbContext())
        {
            dbContext.Orders.AddRange(orders);
            await dbContext.SaveChangesAsync();
        }

        await using var readContext = fixture.CreateDbContext();
        var result = await new OrderRepository(readContext)
            .ListAsync(null, null, CancellationToken.None);

        Assert.Equal(orders.OrderByDescending(order => order.CreatedAt).Select(order => order.Id),
            result.Select(order => order.Id));
        Assert.All(result, order =>
            Assert.Equal(EntityState.Detached, readContext.Entry(order).State));
    }

    [Fact]
    public async Task ListAsync_ordersEqualCreatedAtByIdDescending()
    {
        await fixture.ClearDataAsync();
        var createdAt = new DateTimeOffset(2026, 12, 3, 10, 0, 0, TimeSpan.Zero);
        var lowerId = CreateOrder("Cliente bajo", createdAt);
        var higherId = CreateOrder("Cliente alto", createdAt);

        await using (var dbContext = fixture.CreateDbContext())
        {
            dbContext.Entry(lowerId).Property(order => order.Id).CurrentValue =
                Guid.Parse("00000000-0000-7000-8000-000000000001");
            dbContext.Entry(higherId).Property(order => order.Id).CurrentValue =
                Guid.Parse("00000000-0000-7000-8000-000000000002");
            dbContext.Orders.AddRange(lowerId, higherId);
            await dbContext.SaveChangesAsync();
        }

        await using var readContext = fixture.CreateDbContext();
        var result = await new OrderRepository(readContext)
            .ListAsync(null, null, CancellationToken.None);

        Assert.Equal([higherId.Id, lowerId.Id], result.Select(order => order.Id));
    }

    [Fact]
    public async Task ListAsync_appliesStatusAndDriverFiltersIndividuallyAndTogether()
    {
        await fixture.ClearDataAsync();
        var firstDriver = Driver.Create(Guid.NewGuid(), "Conductor A", true);
        var secondDriver = Driver.Create(Guid.NewGuid(), "Conductor B", true);
        var pending = CreateOrder("Pendiente", new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero));
        var assignedToFirst = CreateOrder("Asignado A", new DateTimeOffset(2026, 12, 2, 10, 0, 0, TimeSpan.Zero));
        var assignedToSecond = CreateOrder("Asignado B", new DateTimeOffset(2026, 12, 3, 10, 0, 0, TimeSpan.Zero));
        Assert.True(assignedToFirst.AssignDriver(firstDriver).IsSuccess);
        Assert.True(assignedToSecond.AssignDriver(secondDriver).IsSuccess);

        await using (var dbContext = fixture.CreateDbContext())
        {
            dbContext.Drivers.AddRange(firstDriver, secondDriver);
            dbContext.Orders.AddRange(pending, assignedToFirst, assignedToSecond);
            await dbContext.SaveChangesAsync();
        }

        await using var readContext = fixture.CreateDbContext();
        var repository = new OrderRepository(readContext);

        var statusResults = await repository.ListAsync(
            OrderStatus.Assigned,
            null,
            CancellationToken.None);
        var driverResults = await repository.ListAsync(
            null,
            firstDriver.Id,
            CancellationToken.None);
        var combinedResults = await repository.ListAsync(
            OrderStatus.Assigned,
            firstDriver.Id,
            CancellationToken.None);

        Assert.Equal(
            new[] { assignedToSecond.Id, assignedToFirst.Id },
            statusResults.Select(order => order.Id));
        Assert.Equal([assignedToFirst.Id], driverResults.Select(order => order.Id));
        Assert.Equal([assignedToFirst.Id], combinedResults.Select(order => order.Id));
    }

    private static Order CreateOrder(string customerName, DateTimeOffset createdAt)
    {
        var result = Order.Create(customerName, "Dirección de entrega", 10m, createdAt);
        Assert.True(result.IsSuccess);
        return result.Value;
    }
}
