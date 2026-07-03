using DeliveryPlatform.DeliveryService.Deliveries;
using Microsoft.EntityFrameworkCore;

namespace DeliveryPlatform.DeliveryService.Data;

public sealed class DeliveryDbContext(DbContextOptions<DeliveryDbContext> options) : DbContext(options)
{
    public DbSet<DeliveryOrder> Deliveries => Set<DeliveryOrder>();
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var delivery = modelBuilder.Entity<DeliveryOrder>();
        delivery.ToTable("deliveries");
        delivery.HasKey(x => x.Id);
        delivery.Property(x => x.PickupAddress).HasMaxLength(300).IsRequired();
        delivery.Property(x => x.DestinationAddress).HasMaxLength(300).IsRequired();
        delivery.Property(x => x.Description).HasMaxLength(500).IsRequired();
        delivery.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        delivery.HasIndex(x => x.CustomerId);
        delivery.HasIndex(x => x.CourierId);
    }
}
