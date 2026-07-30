using DeliveryPlatform.DeliveryService.Deliveries;
using DeliveryPlatform.DeliveryService.Events;
using Microsoft.EntityFrameworkCore;

namespace DeliveryPlatform.DeliveryService.Data;

public sealed class DeliveryDbContext(DbContextOptions<DeliveryDbContext> options) : DbContext(options)
{
    public DbSet<DeliveryOrder> Deliveries => Set<DeliveryOrder>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var delivery = modelBuilder.Entity<DeliveryOrder>();
        delivery.ToTable("deliveries");
        delivery.HasKey(x => x.Id);
        delivery.HasIndex(x => x.RequestId).IsUnique();
        delivery.Property(x => x.PickupAddress).HasMaxLength(300).IsRequired();
        delivery.Property(x => x.DestinationAddress).HasMaxLength(300).IsRequired();
        delivery.Property(x => x.Description).HasMaxLength(500).IsRequired();
        delivery.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        delivery.Property(x => x.Version).IsConcurrencyToken();
        delivery.HasIndex(x => x.CustomerId);
        delivery.HasIndex(x => x.CourierId);

        var outbox = modelBuilder.Entity<OutboxMessage>();
        outbox.ToTable("outbox_messages");
        outbox.HasKey(x => x.Id);
        outbox.Property(x => x.EventType).HasMaxLength(100).IsRequired();
        outbox.Property(x => x.Payload).HasColumnType("jsonb").IsRequired();
        outbox.Property(x => x.LastError).HasMaxLength(1000);
        outbox.HasIndex(x => new { x.ProcessedAt, x.OccurredAt });
    }
}
