using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace LogiTrack.Api.Tests;

public sealed class ApiStartupTests(ApiWebApplicationFactory factory)
    : IClassFixture<ApiWebApplicationFactory>
{
    [Fact]
    public async Task StartsInTestingEnvironment()
    {
        using var client = factory.CreateClient();
        var environment = factory.Services.GetRequiredService<IWebHostEnvironment>();
        using var response = await client.GetAsync("/");

        Assert.Equal("Testing", environment.EnvironmentName);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
