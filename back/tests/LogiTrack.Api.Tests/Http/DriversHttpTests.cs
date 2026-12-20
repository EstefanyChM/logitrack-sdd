using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using LogiTrack.Data.Entities;
using LogiTrack.Services;

namespace LogiTrack.Api.Tests.Http;

public sealed class DriversHttpTests(PostgreSqlFixture fixture)
    : IClassFixture<PostgreSqlFixture>
{
    private const string DriversEndpoint = "/api/v1/drivers";

    [Fact]
    public async Task OperatorListsAllDriversWhenActiveFilterIsOmitted()
    {
        await fixture.ClearDataAsync();
        var activeDriver = Driver.Create("Conductor activo", true);
        var anotherActiveDriver = Driver.Create("Otro conductor activo", true);
        var inactiveDriver = Driver.Create("Conductor inactivo", false);
        await PersistDriversAsync(activeDriver, anotherActiveDriver, inactiveDriver);
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        Authenticate(client, UserRoles.Operator);

        using var response = await client.GetAsync(DriversEndpoint);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync());
        AssertDriverList(body.RootElement, activeDriver, anotherActiveDriver, inactiveDriver);
    }

    [Fact]
    public async Task OperatorFiltersDriversByActiveTrue()
    {
        await fixture.ClearDataAsync();
        var activeDriver = Driver.Create("Conductor activo", true);
        var anotherActiveDriver = Driver.Create("Otro conductor activo", true);
        var inactiveDriver = Driver.Create("Conductor inactivo", false);
        await PersistDriversAsync(activeDriver, anotherActiveDriver, inactiveDriver);
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        Authenticate(client, UserRoles.Operator);

        using var response = await client.GetAsync($"{DriversEndpoint}?active=true");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync());
        AssertDriverList(body.RootElement, activeDriver, anotherActiveDriver);
    }

    [Fact]
    public async Task OperatorFiltersDriversByActiveFalse()
    {
        await fixture.ClearDataAsync();
        var activeDriver = Driver.Create("Conductor activo", true);
        var inactiveDriver = Driver.Create("Conductor inactivo", false);
        await PersistDriversAsync(activeDriver, inactiveDriver);
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        Authenticate(client, UserRoles.Operator);

        using var response = await client.GetAsync($"{DriversEndpoint}?active=false");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync());
        AssertDriverList(body.RootElement, inactiveDriver);
    }

    [Fact]
    public async Task InvalidActiveFilterReturnsValidationProblem()
    {
        await fixture.ClearDataAsync();
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        Authenticate(client, UserRoles.Operator);

        using var response = await client.GetAsync($"{DriversEndpoint}?active=not-a-bool");

        using var problem = await AssertValidationProblemAsync(response);
        Assert.True(problem.RootElement.GetProperty("errors").TryGetProperty("active", out _));
    }

    [Fact]
    public async Task DriverCannotListDrivers()
    {
        await fixture.ClearDataAsync();
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        Authenticate(client, UserRoles.Driver, Guid.NewGuid());

        using var response = await client.GetAsync(DriversEndpoint);

        await AssertProblemAsync(response, HttpStatusCode.Forbidden, "auth.forbidden");
    }

    [Fact]
    public async Task ListingDriversWithoutTokenReturnsUnauthorizedProblem()
    {
        await fixture.ClearDataAsync();
        using var factory = CreateFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(DriversEndpoint);

        await AssertProblemAsync(response, HttpStatusCode.Unauthorized, "auth.unauthorized");
    }

    private ApiWebApplicationFactory CreateFactory()
    {
        return new ApiWebApplicationFactory("Testing", fixture.ConnectionString);
    }

    private async Task PersistDriversAsync(params Driver[] drivers)
    {
        await using var dbContext = fixture.CreateDbContext();
        dbContext.Drivers.AddRange(drivers);
        await dbContext.SaveChangesAsync();
    }

    private static void Authenticate(HttpClient client, string role, Guid? driverId = null)
    {
        var token = TestJwtTokenFactory.Create(role, driverId);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            token);
    }

    private static void AssertDriverList(JsonElement body, params Driver[] expectedDrivers)
    {
        Assert.Equal(JsonValueKind.Array, body.ValueKind);
        var actualDrivers = body.EnumerateArray().ToArray();
        var actualIds = actualDrivers
            .Select(driver => driver.GetProperty("id").GetGuid())
            .ToHashSet();
        var expectedIds = expectedDrivers
            .Select(driver => driver.Id)
            .ToHashSet();

        Assert.Equal(expectedDrivers.Length, actualDrivers.Length);
        Assert.True(expectedIds.SetEquals(actualIds));

        foreach (var actualDriver in actualDrivers)
        {
            Assert.Equal(3, actualDriver.EnumerateObject().Count());
            var actualId = actualDriver.GetProperty("id").GetGuid();
            var expectedDriver = Assert.Single(expectedDrivers, driver => driver.Id == actualId);
            Assert.Equal(expectedDriver.FullName, actualDriver.GetProperty("fullName").GetString());
            Assert.Equal(expectedDriver.IsActive, actualDriver.GetProperty("isActive").GetBoolean());
        }
    }

    private static async Task<JsonDocument> AssertValidationProblemAsync(
        HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);
        var problem = await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync());
        Assert.Equal(
            "validation.failed",
            problem.RootElement.GetProperty("code").GetString());
        return problem;
    }

    private static async Task AssertProblemAsync(
        HttpResponseMessage response,
        HttpStatusCode statusCode,
        string code)
    {
        Assert.Equal(statusCode, response.StatusCode);
        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);
        using var problem = await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync());
        Assert.Equal(code, problem.RootElement.GetProperty("code").GetString());
    }
}
