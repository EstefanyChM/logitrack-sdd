using LogiTrack.Data.Entities;
using LogiTrack.Data.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LogiTrack.Data.Repositories;

internal sealed class DriverRepository(LogiTrackDbContext context) : IDriverRepository
{
    public Task<Driver?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return context.Drivers
            .AsNoTracking()
            .SingleOrDefaultAsync(driver => driver.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<Driver>> ListAsync(
        bool? isActive,
        CancellationToken cancellationToken)
    {
        var query = context.Drivers.AsNoTracking();

        if (isActive.HasValue)
        {
            query = query.Where(driver => driver.IsActive == isActive.Value);
        }

        return await query
            .OrderBy(driver => driver.FullName)
            .ToListAsync(cancellationToken);
    }
}
