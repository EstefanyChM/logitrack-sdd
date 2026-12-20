using LogiTrack.Data.Entities;
using LogiTrack.Data.Repositories;
using LogiTrack.Services.Drivers;
using NSubstitute;

namespace LogiTrack.Services.Tests.Drivers;

public sealed class DriversServiceTests
{
    [Fact]
    public async Task ListAsync_WithoutFilter_MapsEveryDriverAndForwardsNullFilter()
    {
        var active = Driver.Create("Ana Activa", true);
        var inactive = Driver.Create("Bruno Inactivo", false);
        var expectedDrivers = new[] { active, inactive };
        var repository = Substitute.For<IDriverRepository>();
        repository.ListAsync(null, Arg.Any<CancellationToken>())
            .Returns((IReadOnlyList<Driver>)expectedDrivers);
        var service = new DriversService(repository);

        var result = await service.ListAsync(null, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Collection(
            result.Value,
            response =>
            {
                Assert.Equal(active.Id, response.Id);
                Assert.Equal(active.FullName, response.FullName);
                Assert.Equal(active.IsActive, response.IsActive);
            },
            response =>
            {
                Assert.Equal(inactive.Id, response.Id);
                Assert.Equal(inactive.FullName, response.FullName);
                Assert.Equal(inactive.IsActive, response.IsActive);
            });
        await repository.Received(1).ListAsync(null, CancellationToken.None);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ListAsync_WithFilterForwardsValueAndMapsDriver(bool isActive)
    {
        var driver = Driver.Create("Conductor", isActive);
        var repository = Substitute.For<IDriverRepository>();
        repository.ListAsync(isActive, Arg.Any<CancellationToken>())
            .Returns((IReadOnlyList<Driver>)[driver]);
        var service = new DriversService(repository);
        using var cancellationSource = new CancellationTokenSource();
        var cancellationToken = cancellationSource.Token;

        var result = await service.ListAsync(isActive, cancellationToken);

        Assert.True(result.IsSuccess);
        var response = Assert.Single(result.Value);
        Assert.Equal(driver.Id, response.Id);
        Assert.Equal(driver.FullName, response.FullName);
        Assert.Equal(driver.IsActive, response.IsActive);
        await repository.Received(1).ListAsync(isActive, cancellationToken);
    }
}
