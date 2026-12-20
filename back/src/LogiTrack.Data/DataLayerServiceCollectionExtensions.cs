using LogiTrack.Data.Seeding;
using LogiTrack.Data.Persistence;
using LogiTrack.Data.Repositories;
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
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IDriverRepository, DriverRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<DevelopmentDriverSeeder>();
        services.AddHostedService<DevelopmentDriverSeederHostedService>();

        return services;
    }
}
