using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using LogiTrack.Api.Tests.Http;

namespace LogiTrack.Api.Tests;

public sealed class ApiWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _environment;
    private readonly string? _connectionString;

    public ApiWebApplicationFactory()
        : this("Testing")
    {
    }

    internal ApiWebApplicationFactory(string environment, string? connectionString = null)
    {
        _environment = environment;
        _connectionString = connectionString;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(_environment);
        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            var settings = TestJwtTokenFactory.AuthenticationConfiguration();
            if (_connectionString is not null)
            {
                settings["ConnectionStrings:LogiTrack"] = _connectionString;
            }

            configuration.AddInMemoryCollection(settings);
        });
        builder.ConfigureServices(services =>
            services
                .AddControllers()
                .AddApplicationPart(typeof(ModelValidationTestController).Assembly));
    }
}
