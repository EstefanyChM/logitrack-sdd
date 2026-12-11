using LogiTrack.Common;
using LogiTrack.Data.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LogiTrack.Data.Repositories;

internal sealed class UnitOfWork(LogiTrackDbContext context) : IUnitOfWork
{
    public async Task<Result> SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await context.SaveChangesAsync(cancellationToken);
            return Result.Success();
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result.Failure(
                Error.Conflict(
                    "order.concurrency_conflict",
                    "El pedido fue modificado por otra operación."));
        }
    }
}
