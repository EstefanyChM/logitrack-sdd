using LogiTrack.Common;

namespace LogiTrack.Data.Repositories;

public interface IUnitOfWork
{
    Task<Result> SaveChangesAsync(CancellationToken cancellationToken);
}
