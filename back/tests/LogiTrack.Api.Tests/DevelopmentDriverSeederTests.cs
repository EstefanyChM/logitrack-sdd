using LogiTrack.Data.Seeding;
using Microsoft.EntityFrameworkCore;

namespace LogiTrack.Api.Tests;

public sealed class DevelopmentDriverSeederTests(PostgreSqlFixture fixture)
    : IClassFixture<PostgreSqlFixture>
{
    [Fact]
    public async Task SeederIsIdempotentAndCreatesBothDriversIncludingInactive()
    {
        await fixture.ClearDriversAsync();
        await using var dbContext = fixture.CreateDbContext();
        var seeder = new DevelopmentDriverSeeder(dbContext);

        await seeder.SeedAsync(CancellationToken.None);
        await seeder.SeedAsync(CancellationToken.None);

        var drivers = await dbContext.Drivers.AsNoTracking().ToListAsync();

        Assert.Equal(2, drivers.Count);
        Assert.Contains(drivers, driver =>
            driver.Id == Guid.Parse("fa85f645-7174-4562-b3fc-2c963f66afa6")
            && driver.FullName == "Carlos Quispe"
            && driver.IsActive);
        Assert.Contains(drivers, driver =>
            driver.Id == Guid.Parse("b22c6d89-4d17-48be-a438-5f3c6a1e07a1")
            && driver.FullName == "Marta Rojas"
            && !driver.IsActive);
    }

    [Fact]
    public async Task TestingHostDoesNotSeedDrivers()
    {
        await fixture.ClearDriversAsync();
        using var factory = new ApiWebApplicationFactory("Testing", fixture.ConnectionString);
        using var client = factory.CreateClient();
        using var response = await client.GetAsync("/");
        await using var dbContext = fixture.CreateDbContext();

        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
        Assert.Empty(await dbContext.Drivers.AsNoTracking().ToListAsync());
    }

    [Fact]
    public async Task DevelopmentHostSeedsDrivers()
    {
        await fixture.ClearDriversAsync();
        using var factory = new ApiWebApplicationFactory("Development", fixture.ConnectionString);
        using var client = factory.CreateClient();
        using var response = await client.GetAsync("/");
        await using var dbContext = fixture.CreateDbContext();
        var drivers = await dbContext.Drivers.AsNoTracking().ToListAsync();

        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(2, drivers.Count);
        Assert.Contains(drivers, driver => !driver.IsActive);
    }
}
