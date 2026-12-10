using LogiTrack.Data.Persistence;
using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;

namespace LogiTrack.Api.Tests;

public sealed class PostgreSqlFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:18")
        .Build();

    public string ConnectionString => _container.GetConnectionString();

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        await using var dbContext = CreateDbContext();
        await dbContext.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        await _container.DisposeAsync();
    }

    internal LogiTrackDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<LogiTrackDbContext>()
            .UseNpgsql(ConnectionString)
            .Options;

        return new LogiTrackDbContext(options);
    }

    public async Task ClearDriversAsync()
    {
        await using var dbContext = CreateDbContext();
        await dbContext.Drivers.ExecuteDeleteAsync();
    }

    public async Task ClearDataAsync()
    {
        await using var dbContext = CreateDbContext();
        await dbContext.Orders.ExecuteDeleteAsync();
        await dbContext.Drivers.ExecuteDeleteAsync();
    }
}
