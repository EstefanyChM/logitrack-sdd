using LogiTrack.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LogiTrack.Data.Persistence.Configurations;

internal sealed class DriverConfiguration : IEntityTypeConfiguration<Driver>
{
    public void Configure(EntityTypeBuilder<Driver> builder)
    {
        builder.ToTable("Drivers");
        builder.HasKey(driver => driver.Id);
        builder.Property(driver => driver.FullName)
            .HasMaxLength(120)
            .IsRequired();
        builder.Property(driver => driver.IsActive)
            .IsRequired();
    }
}
