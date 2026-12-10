using LogiTrack.Common;
using LogiTrack.Data.Repositories;
using LogiTrack.Services.Drivers.Dtos;
using LogiTrack.Services.Drivers.Interfaces;

namespace LogiTrack.Services.Drivers;

public sealed class DriversService(IDriverRepository drivers) : IDriverService
{
    public async Task<Result<IReadOnlyList<DriverResponse>>> ListAsync(
        bool? isActive,
        CancellationToken cancellationToken)
    {
        var driversList = await drivers.ListAsync(isActive, cancellationToken);
        IReadOnlyList<DriverResponse> responses = driversList
            .Select(driver => new DriverResponse(driver.Id, driver.FullName, driver.IsActive))
            .ToArray();

        return Result<IReadOnlyList<DriverResponse>>.Success(responses);
    }
}
