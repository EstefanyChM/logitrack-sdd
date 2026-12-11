using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace LogiTrack.Api.Tests.Http;

public sealed class CorsTests(ApiWebApplicationFactory factory)
    : IClassFixture<ApiWebApplicationFactory>
{
    private const string AllowedOrigin = "http://localhost:4200";

    [Fact]
    public async Task PreflightFromAllowedOriginReturnsCorsHeadersWithoutCredentials()
    {
        using var client = factory.CreateClient();
        using var request = CreatePreflightRequest(AllowedOrigin);
        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        AssertAllowedOrigin(response, AllowedOrigin);
        Assert.Contains(
            "GET",
            Assert.Single(response.Headers.GetValues("Access-Control-Allow-Methods")),
            StringComparison.OrdinalIgnoreCase);
        var allowedHeaders = string.Join(
            ",",
            response.Headers.GetValues("Access-Control-Allow-Headers"));
        Assert.Contains("Authorization", allowedHeaders, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Content-Type", allowedHeaders, StringComparison.OrdinalIgnoreCase);
        Assert.False(response.Headers.Contains("Access-Control-Allow-Credentials"));
    }

    [Fact]
    public async Task PreflightFromDisallowedOriginDoesNotReturnAllowOriginHeader()
    {
        using var client = factory.CreateClient();
        using var request = CreatePreflightRequest("https://untrusted.example");
        using var response = await client.SendAsync(request);

        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
        Assert.False(response.Headers.Contains("Access-Control-Allow-Credentials"));
    }

    [Fact]
    public async Task RealRequestFromAllowedOriginReturnsCorsHeader()
    {
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/");
        request.Headers.Add("Origin", AllowedOrigin);
        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        AssertAllowedOrigin(response, AllowedOrigin);
        Assert.False(response.Headers.Contains("Access-Control-Allow-Credentials"));
    }

    [Fact]
    public async Task EmptyConfiguredOriginsAllowNoOrigin()
    {
        using var emptyOriginsFactory = new ApiWebApplicationFactory(
            "Testing",
            corsAllowedOrigins: Array.Empty<string>());
        Assert.Equal(
            string.Empty,
            emptyOriginsFactory.Services.GetRequiredService<IConfiguration>()[
                "Cors:AllowedOrigins:0"]);
        using var client = emptyOriginsFactory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/");
        request.Headers.Add("Origin", AllowedOrigin);
        using var response = await client.SendAsync(request);

        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public void WildcardCorsOriginPreventsHostStartup()
    {
        using var wildcardFactory = new ApiWebApplicationFactory(
            "Testing",
            corsAllowedOrigins: ["*"]);

        var exception = Assert.Throws<InvalidOperationException>(
            () => wildcardFactory.CreateClient());

        Assert.Contains("Cors:AllowedOrigins", exception.Message, StringComparison.Ordinal);
        Assert.Contains("'*'", exception.Message, StringComparison.Ordinal);
    }

    private static HttpRequestMessage CreatePreflightRequest(string origin)
    {
        var request = new HttpRequestMessage(HttpMethod.Options, "/");
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "GET");
        request.Headers.Add(
            "Access-Control-Request-Headers",
            "Authorization, Content-Type");
        return request;
    }

    private static void AssertAllowedOrigin(HttpResponseMessage response, string origin)
    {
        Assert.Equal(
            origin,
            Assert.Single(response.Headers.GetValues("Access-Control-Allow-Origin")));
    }
}
