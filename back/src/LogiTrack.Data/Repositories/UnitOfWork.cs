using LogiTrack.Data.Persistence;

namespace LogiTrack.Data.Repositories;

internal sealed class UnitOfWork(LogiTrackDbContext context) : IUnitOfWork
{
    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        await context.SaveChangesAsync(cancellationToken);
    }
}
