using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using LogiTrack.Api.Tests.Http;

namespace LogiTrack.Api.Tests;

public sealed class ApiWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _environment;
    private readonly string? _connectionString;
    private readonly IReadOnlyList<string> _corsAllowedOrigins;
    private readonly ILoggerProvider? _loggerProvider;

    public ApiWebApplicationFactory()
        : this("Testing", corsAllowedOrigins: ["http://localhost:4200"])
    {
    }

    internal ApiWebApplicationFactory(
        string environment,
        string? connectionString = null,
        IReadOnlyList<string>? corsAllowedOrigins = null,
        ILoggerProvider? loggerProvider = null)
    {
        _environment = environment;
        _connectionString = connectionString;
        _corsAllowedOrigins = corsAllowedOrigins ?? ["http://localhost:4200"];
        _loggerProvider = loggerProvider;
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

            settings["Cors:AllowedOrigins:0"] = _corsAllowedOrigins.Count == 0
                ? string.Empty
                : _corsAllowedOrigins[0];
            for (var index = 1; index < _corsAllowedOrigins.Count; index++)
            {
                settings[$"Cors:AllowedOrigins:{index}"] = _corsAllowedOrigins[index];
            }

            configuration.AddInMemoryCollection(settings);
        });
        builder.ConfigureServices(services =>
        {
            if (_loggerProvider is not null)
            {
                services.AddSingleton(_loggerProvider);
            }

            services
                .AddControllers()
                .AddApplicationPart(typeof(ModelValidationTestController).Assembly);
        });
    }
}
