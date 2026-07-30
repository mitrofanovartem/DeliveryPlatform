using DeliveryPlatform.CourierService.Couriers;
using Microsoft.EntityFrameworkCore;

namespace DeliveryPlatform.CourierService.Data;

public sealed class CourierDbContext(DbContextOptions<CourierDbContext> options) : DbContext(options)
{
    public DbSet<Courier> Couriers => Set<Courier>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var courier = modelBuilder.Entity<Courier>();
        courier.ToTable("couriers");
        courier.HasKey(x => x.Id);
        courier.Property(x => x.FullName).HasMaxLength(100).IsRequired();
        courier.Property(x => x.Phone).HasMaxLength(30).IsRequired();
        courier.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        courier.HasIndex(x => x.Phone).IsUnique();
        courier.HasIndex(x => x.ActiveDeliveryId).IsUnique();
    }
}
