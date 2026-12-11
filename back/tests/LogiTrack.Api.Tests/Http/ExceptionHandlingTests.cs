using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using LogiTrack.Services;

namespace LogiTrack.Api.Tests.Http;

public sealed class ExceptionHandlingTests
{
    [Fact]
    public async Task UnexpectedExceptionReturnsSafeProblemDetailsAndDoesNotLogRequestToken()
    {
        using var loggerProvider = new CapturingLoggerProvider();
        using var factory = new ApiWebApplicationFactory(
            "Testing",
            loggerProvider: loggerProvider);
        using var client = factory.CreateClient();
        var token = TestJwtTokenFactory.Create(UserRoles.Operator);
        using var request = new HttpRequestMessage(HttpMethod.Get, "/test/auth/throw");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var response = await client.SendAsync(request);
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);
        using var document = JsonDocument.Parse(body);
        Assert.Equal(
            "server.unexpected_error",
            document.RootElement.GetProperty("code").GetString());
        Assert.Equal(
            "Internal Server Error",
            document.RootElement.GetProperty("title").GetString());
        Assert.Equal(
            "Ocurrió un error inesperado.",
            document.RootElement.GetProperty("detail").GetString());
        Assert.DoesNotContain("detalle secreto", body, StringComparison.Ordinal);
        Assert.DoesNotContain("StackTrace", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(
            loggerProvider.Entries,
            entry => entry.Contains(token, StringComparison.Ordinal));
        Assert.DoesNotContain(
            loggerProvider.Entries,
            entry => entry.Contains("Bearer ", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(
            loggerProvider.Entries,
            entry => entry.Contains(
                "Unhandled exception while processing the request.",
                StringComparison.Ordinal));
        Assert.Contains(
            loggerProvider.Entries,
            entry => entry.Contains(
                nameof(InvalidOperationException),
                StringComparison.Ordinal));
    }
}
