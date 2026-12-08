using LogiTrack.Data.Entities;

namespace LogiTrack.Data.Repositories;

public interface IOrderRepository
{
    Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task AddAsync(Order order, CancellationToken cancellationToken);

    /// <summary>Returns matching orders ordered by creation time descending.</summary>
    Task<IReadOnlyList<Order>> ListAsync(
        OrderStatus? status,
        Guid? driverId,
        CancellationToken cancellationToken);
}
