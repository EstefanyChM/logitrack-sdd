using LogiTrack.Data.Entities;
using LogiTrack.Data.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LogiTrack.Data.Repositories;

internal sealed class OrderRepository(LogiTrackDbContext context) : IOrderRepository
{
    public Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return context.Orders.SingleOrDefaultAsync(
            order => order.Id == id,
            cancellationToken);
    }

    public async Task AddAsync(Order order, CancellationToken cancellationToken)
    {
        await context.Orders.AddAsync(order, cancellationToken);
    }

    public async Task<IReadOnlyList<Order>> ListAsync(
        OrderStatus? status,
        Guid? driverId,
        CancellationToken cancellationToken)
    {
        var query = context.Orders.AsNoTracking();

        if (status.HasValue)
        {
            query = query.Where(order => order.Status == status.Value);
        }

        if (driverId.HasValue)
        {
            query = query.Where(order => order.DriverId == driverId.Value);
        }

        return await query
            .OrderByDescending(order => order.CreatedAt)
            .ThenByDescending(order => order.Id)
            .ToListAsync(cancellationToken);
    }
}
