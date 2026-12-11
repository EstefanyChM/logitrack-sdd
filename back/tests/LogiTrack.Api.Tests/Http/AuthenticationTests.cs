using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using LogiTrack.Services;

namespace LogiTrack.Api.Tests.Http;

public sealed class AuthenticationTests(ApiWebApplicationFactory factory)
    : IClassFixture<ApiWebApplicationFactory>
{
    [Fact]
    public async Task MissingTokenReturnsUnauthorizedProblemDetails()
    {
        using var client = factory.CreateClient();
        using var response = await SendAsync(client, "/test/auth/operator");

        await AssertProblemDetailsAsync(
            response,
            HttpStatusCode.Unauthorized,
            "auth.unauthorized");
    }

    [Fact]
    public async Task ExpiredTokenReturnsUnauthorized()
    {
        using var client = factory.CreateClient();
        var token = TestJwtTokenFactory.Create(
            UserRoles.Operator,
            expiresAt: DateTimeOffset.UtcNow.AddHours(-1));
        using var response = await SendAsync(client, "/test/auth/operator", token);

        await AssertProblemDetailsAsync(
            response,
            HttpStatusCode.Unauthorized,
            "auth.unauthorized");
    }

    [Fact]
    public async Task WrongIssuerReturnsUnauthorized()
    {
        using var client = factory.CreateClient();
        var token = TestJwtTokenFactory.Create(
            UserRoles.Operator,
            issuer: "https://wrong-issuer.test");
        using var response = await SendAsync(client, "/test/auth/operator", token);

        await AssertProblemDetailsAsync(
            response,
            HttpStatusCode.Unauthorized,
            "auth.unauthorized");
    }

    [Fact]
    public async Task WrongAudienceReturnsUnauthorized()
    {
        using var client = factory.CreateClient();
        var token = TestJwtTokenFactory.Create(
            UserRoles.Operator,
            audience: "wrong-audience");
        using var response = await SendAsync(client, "/test/auth/operator", token);

        await AssertProblemDetailsAsync(
            response,
            HttpStatusCode.Unauthorized,
            "auth.unauthorized");
    }

    [Fact]
    public async Task TokenSignedWithAnotherKeyReturnsUnauthorized()
    {
        using var client = factory.CreateClient();
        var token = TestJwtTokenFactory.Create(
            UserRoles.Operator,
            signingSecret: TestJwtTokenFactory.DifferentSigningSecret);
        using var response = await SendAsync(client, "/test/auth/operator", token);

        await AssertProblemDetailsAsync(
            response,
            HttpStatusCode.Unauthorized,
            "auth.unauthorized");
    }

    [Fact]
    public async Task OperatorTokenAuthorizesOperatorPolicy()
    {
        using var client = factory.CreateClient();
        var token = TestJwtTokenFactory.Create(UserRoles.Operator);
        using var response = await SendAsync(client, "/test/auth/operator", token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task DriverTokenWithDriverIdAuthorizesDriverPolicy()
    {
        using var client = factory.CreateClient();
        var driverId = Guid.Parse("fa85f645-7174-4562-b3fc-2c963f66afa6");
        var token = TestJwtTokenFactory.Create(UserRoles.Driver, driverId);
        using var response = await SendAsync(client, "/test/auth/driver", token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task DriverPolicyDoesNotRequireDriverIdClaim()
    {
        using var client = factory.CreateClient();
        var token = TestJwtTokenFactory.Create(UserRoles.Driver);
        using var response = await SendAsync(client, "/test/auth/driver", token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData(UserRoles.Driver, "/test/auth/operator")]
    [InlineData(UserRoles.Operator, "/test/auth/driver")]
    public async Task WrongRoleReturnsForbiddenProblemDetails(string role, string path)
    {
        using var client = factory.CreateClient();
        var driverId = role == UserRoles.Driver
            ? Guid.Parse("fa85f645-7174-4562-b3fc-2c963f66afa6")
            : (Guid?)null;
        var token = TestJwtTokenFactory.Create(role, driverId);
        using var response = await SendAsync(client, path, token);

        await AssertProblemDetailsAsync(
            response,
            HttpStatusCode.Forbidden,
            "auth.forbidden");
    }

    [Fact]
    public async Task MeReturnsRawRoleAndDriverIdClaims()
    {
        using var client = factory.CreateClient();
        var driverId = Guid.Parse("fa85f645-7174-4562-b3fc-2c963f66afa6");
        var token = TestJwtTokenFactory.Create(UserRoles.Driver, driverId);
        using var response = await SendAsync(client, "/test/auth/me", token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var document = await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync());
        Assert.Equal(
            UserRoles.Driver,
            document.RootElement.GetProperty("role").GetString());
        Assert.Equal(
            driverId.ToString(),
            document.RootElement.GetProperty("driverId").GetString());
    }

    private static async Task<HttpResponseMessage> SendAsync(
        HttpClient client,
        string path,
        string? token = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        if (token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return await client.SendAsync(request);
    }

    private static async Task AssertProblemDetailsAsync(
        HttpResponseMessage response,
        HttpStatusCode expectedStatus,
        string expectedCode)
    {
        Assert.Equal(expectedStatus, response.StatusCode);
        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);
        using var document = await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync());
        Assert.Equal(
            expectedCode,
            document.RootElement.GetProperty("code").GetString());
    }
}
