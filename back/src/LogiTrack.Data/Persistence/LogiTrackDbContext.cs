using LogiTrack.Data.Entities;
using LogiTrack.Data.Persistence.Configurations;
using Microsoft.EntityFrameworkCore;

namespace LogiTrack.Data.Persistence;

internal sealed class LogiTrackDbContext : DbContext
{
    public LogiTrackDbContext(DbContextOptions<LogiTrackDbContext> options)
        : base(options)
    {
    }

    public DbSet<Order> Orders => Set<Order>();

    public DbSet<Driver> Drivers => Set<Driver>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new OrderConfiguration());
        modelBuilder.ApplyConfiguration(new DriverConfiguration());
    }
}
