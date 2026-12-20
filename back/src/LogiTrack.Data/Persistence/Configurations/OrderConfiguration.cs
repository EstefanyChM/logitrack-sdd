using LogiTrack.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LogiTrack.Data.Persistence.Configurations;

internal sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("Orders");
        builder.HasKey(order => order.Id);
        builder.Property(order => order.CustomerName)
            .HasMaxLength(120)
            .IsRequired();
        builder.Property(order => order.DeliveryAddress)
            .HasMaxLength(250)
            .IsRequired();
        builder.Property(order => order.TotalAmount)
            .HasPrecision(9, 2)
            .IsRequired();
        builder.Property(order => order.Status)
            .HasConversion<string>()
            .IsRequired();
        builder.Property(order => order.DriverId);
        builder.Property(order => order.CreatedAt)
            .HasColumnType("timestamp with time zone")
            .IsRequired();
        builder.Property(order => order.Version)
            .IsRowVersion();
        builder.HasOne<Driver>()
            .WithMany()
            .HasForeignKey(order => order.DriverId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(order => order.Status);
        builder.HasIndex(order => order.DriverId);
    }
}
