using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace LogiTrack.Api.Tests.Http;

public sealed class ModelValidationTests(ApiWebApplicationFactory factory)
    : IClassFixture<ApiWebApplicationFactory>
{
    private const string Endpoint = "/test/model-validation";
    private const string StatusEndpoint = "/test/model-validation/status";

    [Fact]
    public async Task MissingCustomerNameReturnsStandardValidationProblem()
    {
        using var client = factory.CreateClient();
        using var response = await client.PostAsJsonAsync(Endpoint, new
        {
            deliveryAddress = "Av. Central 123",
            totalAmount = 10.50m
        });

        using var problem = await AssertValidationProblemAsync(response);
        var errors = problem.RootElement.GetProperty("errors");

        Assert.True(errors.TryGetProperty("customerName", out _));
        Assert.DoesNotContain(errors.EnumerateObject(), error =>
            error.Name.StartsWith("$.", StringComparison.Ordinal)
            || error.Name.StartsWith("request.", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task IncorrectTotalAmountTypeReturnsFieldValidationProblem()
    {
        using var client = factory.CreateClient();
        using var response = await client.PostAsJsonAsync(Endpoint, new
        {
            customerName = "Ana",
            deliveryAddress = "Av. Central 123",
            totalAmount = "abc"
        });

        using var problem = await AssertValidationProblemAsync(response);
        Assert.True(problem.RootElement.GetProperty("errors").TryGetProperty("totalAmount", out _));
    }

    [Fact]
    public async Task MalformedJsonReturnsBodyValidationProblem()
    {
        using var client = factory.CreateClient();
        using var content = new StringContent("{", Encoding.UTF8, "application/json");
        using var response = await client.PostAsync(Endpoint, content);

        using var problem = await AssertValidationProblemAsync(response);
        Assert.True(problem.RootElement.GetProperty("errors").TryGetProperty("body", out _));
    }

    [Fact]
    public async Task LongCustomerNamePassesShapeValidation()
    {
        using var client = factory.CreateClient();
        using var response = await client.PostAsJsonAsync(Endpoint, new
        {
            customerName = new string('A', 121),
            deliveryAddress = "Av. Central 123",
            totalAmount = 10.50m
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData("{\"newStatus\":7}")]
    [InlineData("{\"newStatus\":\"foo\"}")]
    [InlineData("{\"newStatus\":\"1\"}")]
    [InlineData("{\"newStatus\":\"Pending,Assigned\"}")]
    [InlineData("{\"newStatus\":\"Assigned,InTransit\"}")]
    public async Task InvalidNewStatusReturnsFieldValidationProblem(string json)
    {
        using var client = factory.CreateClient();
        using var content = new StringContent(json, Encoding.UTF8, "application/json");
        using var response = await client.PostAsync(StatusEndpoint, content);

        using var problem = await AssertValidationProblemAsync(response);
        var errors = problem.RootElement.GetProperty("errors");

        Assert.True(errors.TryGetProperty("newStatus", out _));
        Assert.False(errors.TryGetProperty("body", out _));
    }

    [Fact]
    public async Task InTransitNewStatusPassesValidation()
    {
        using var client = factory.CreateClient();
        using var response = await client.PostAsJsonAsync(StatusEndpoint, new
        {
            newStatus = "InTransit"
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync());
        Assert.Equal(
            "InTransit",
            body.RootElement.GetProperty("newStatus").GetString());
    }

    [Fact]
    public async Task MissingNewStatusReturnsFieldValidationProblem()
    {
        using var client = factory.CreateClient();
        using var response = await client.PostAsJsonAsync(StatusEndpoint, new { });

        using var problem = await AssertValidationProblemAsync(response);
        var errors = problem.RootElement.GetProperty("errors");

        Assert.True(errors.TryGetProperty("newStatus", out _));
        Assert.False(errors.TryGetProperty("body", out _));
    }

    private static async Task<JsonDocument> AssertValidationProblemAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        using var responseStream = await response.Content.ReadAsStreamAsync();
        var problem = await JsonDocument.ParseAsync(responseStream);
        Assert.Equal("validation.failed", problem.RootElement.GetProperty("code").GetString());

        return problem;
    }
}
