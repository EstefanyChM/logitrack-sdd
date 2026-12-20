using LogiTrack.Data.Entities;
using LogiTrack.Data.Repositories;
using Microsoft.EntityFrameworkCore;

namespace LogiTrack.Api.Tests.Persistence;

public sealed class DriverRepositoryIntegrationTests(PostgreSqlFixture fixture)
    : IClassFixture<PostgreSqlFixture>
{
    [Fact]
    public async Task Repository_listsAllAndFiltersActiveDriversAndFindsById()
    {
        await fixture.ClearDataAsync();
        var active = Driver.Create(Guid.NewGuid(), "Ana Activa", true);
        var inactive = Driver.Create(Guid.NewGuid(), "Bruno Inactivo", false);

        await using (var dbContext = fixture.CreateDbContext())
        {
            dbContext.Drivers.AddRange(inactive, active);
            await dbContext.SaveChangesAsync();
        }

        await using var readContext = fixture.CreateDbContext();
        var repository = new DriverRepository(readContext);

        var all = await repository.ListAsync(null, CancellationToken.None);
        var actives = await repository.ListAsync(true, CancellationToken.None);
        var inactives = await repository.ListAsync(false, CancellationToken.None);
        var existing = await repository.GetByIdAsync(active.Id, CancellationToken.None);
        var missing = await repository.GetByIdAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.Equal(new[] { active.Id, inactive.Id }, all.Select(driver => driver.Id));
        Assert.Equal([active.Id], actives.Select(driver => driver.Id));
        Assert.Equal([inactive.Id], inactives.Select(driver => driver.Id));
        Assert.NotNull(existing);
        Assert.Equal(active.Id, existing.Id);
        Assert.Null(missing);
        Assert.All(all, driver =>
            Assert.Equal(EntityState.Detached, readContext.Entry(driver).State));
        Assert.Equal(EntityState.Detached, readContext.Entry(existing).State);
    }
}
