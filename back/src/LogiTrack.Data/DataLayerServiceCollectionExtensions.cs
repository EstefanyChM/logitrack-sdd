using LogiTrack.Data.Seeding;
using LogiTrack.Data.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace LogiTrack.Data;

public static class DataLayerServiceCollectionExtensions
{
    public static IServiceCollection AddDataLayer(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<LogiTrackDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("LogiTrack")));
        services.AddScoped<DevelopmentDriverSeeder>();
        services.AddHostedService<DevelopmentDriverSeederHostedService>();

        return services;
    }
}
