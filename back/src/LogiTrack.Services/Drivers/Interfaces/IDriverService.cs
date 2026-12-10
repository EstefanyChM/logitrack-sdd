using LogiTrack.Common;
using LogiTrack.Services.Drivers.Dtos;

namespace LogiTrack.Services.Drivers.Interfaces;

public interface IDriverService
{
    Task<Result<IReadOnlyList<DriverResponse>>> ListAsync(
        bool? isActive,
        CancellationToken cancellationToken);
}
