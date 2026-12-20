using LogiTrack.Data.Entities;

namespace LogiTrack.Data.Repositories;

public interface IDriverRepository
{
    Task<Driver?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<Driver>> ListAsync(bool? isActive, CancellationToken cancellationToken);
}
