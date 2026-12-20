using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace LogiTrack.Data.Seeding;

internal sealed class DevelopmentDriverSeederHostedService(
    IServiceScopeFactory serviceScopeFactory,
    IHostEnvironment hostEnvironment) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (!hostEnvironment.IsDevelopment())
        {
            return;
        }

        await using var scope = serviceScopeFactory.CreateAsyncScope();
        var seeder = scope.ServiceProvider.GetRequiredService<DevelopmentDriverSeeder>();
        await seeder.SeedAsync(cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
