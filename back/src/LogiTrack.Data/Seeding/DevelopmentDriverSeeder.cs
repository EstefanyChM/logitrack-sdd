using LogiTrack.Data.Entities;
using LogiTrack.Data.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LogiTrack.Data.Seeding;

internal sealed class DevelopmentDriverSeeder(LogiTrackDbContext dbContext)
{
    private static readonly Guid ActiveDriverId = Guid.Parse("fa85f645-7174-4562-b3fc-2c963f66afa6");
    private static readonly Guid InactiveDriverId = Guid.Parse("b22c6d89-4d17-48be-a438-5f3c6a1e07a1");

    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        await AddIfMissingAsync(ActiveDriverId, "Carlos Quispe", true, cancellationToken);
        await AddIfMissingAsync(InactiveDriverId, "Marta Rojas", false, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task AddIfMissingAsync(
        Guid id,
        string fullName,
        bool isActive,
        CancellationToken cancellationToken)
    {
        if (!await dbContext.Drivers.AnyAsync(driver => driver.Id == id, cancellationToken))
        {
            dbContext.Drivers.Add(Driver.Create(id, fullName, isActive));
        }
    }
}
