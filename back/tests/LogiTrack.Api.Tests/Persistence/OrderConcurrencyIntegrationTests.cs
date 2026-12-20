using LogiTrack.Common;
using LogiTrack.Data.Entities;
using LogiTrack.Data.Repositories;
using Microsoft.EntityFrameworkCore;

namespace LogiTrack.Api.Tests.Persistence;

public sealed class OrderConcurrencyIntegrationTests(PostgreSqlFixture fixture)
    : IClassFixture<PostgreSqlFixture>
{
    [Fact]
    public async Task SaveChangesAsync_ReturnsConflictForStaleOrderAndPreservesFirstUpdate()
    {
        await fixture.ClearDataAsync();
        var firstDriver = Driver.Create(Guid.NewGuid(), "Conductor A", true);
        var secondDriver = Driver.Create(Guid.NewGuid(), "Conductor B", true);
        var creation = Order.Create(
            "Cliente",
            "Dirección",
            10m,
            new DateTimeOffset(2026, 12, 10, 10, 0, 0, TimeSpan.Zero));
        Assert.True(creation.IsSuccess);
        var order = creation.Value;

        await using (var seedContext = fixture.CreateDbContext())
        {
            seedContext.Drivers.AddRange(firstDriver, secondDriver);
            await seedContext.SaveChangesAsync();
            seedContext.Orders.Add(order);
            await seedContext.SaveChangesAsync();
        }

        await using var firstContext = fixture.CreateDbContext();
        await using var secondContext = fixture.CreateDbContext();
        var firstRepository = new OrderRepository(firstContext);
        var secondRepository = new OrderRepository(secondContext);
        var firstOrder = await firstRepository.GetByIdAsync(order.Id, CancellationToken.None);
        var secondOrder = await secondRepository.GetByIdAsync(order.Id, CancellationToken.None);
        var trackedFirstDriver = await firstContext.Drivers
            .SingleAsync(driver => driver.Id == firstDriver.Id);
        var trackedSecondDriver = await secondContext.Drivers
            .SingleAsync(driver => driver.Id == secondDriver.Id);

        Assert.NotNull(firstOrder);
        Assert.NotNull(secondOrder);
        Assert.True(firstOrder.AssignDriver(trackedFirstDriver).IsSuccess);
        Assert.True(secondOrder.AssignDriver(trackedSecondDriver).IsSuccess);

        var firstSave = await new UnitOfWork(firstContext).SaveChangesAsync(CancellationToken.None);
        var secondSave = await new UnitOfWork(secondContext).SaveChangesAsync(CancellationToken.None);

        Assert.True(firstSave.IsSuccess);
        Assert.True(secondSave.IsFailure);
        var conflict = Assert.IsType<Error>(secondSave.Error);
        Assert.Equal("order.concurrency_conflict", conflict.Code);
        Assert.Equal(ErrorType.Conflict, conflict.Type);

        await using var verifyContext = fixture.CreateDbContext();
        var persistedOrder = await verifyContext.Orders
            .AsNoTracking()
            .SingleAsync(candidate => candidate.Id == order.Id);
        Assert.Equal(OrderStatus.Assigned, persistedOrder.Status);
        Assert.Equal(firstDriver.Id, persistedOrder.DriverId);
    }
}
