using DeliveryPlatform.NotificationService.Notifications;
using Microsoft.EntityFrameworkCore;

namespace DeliveryPlatform.NotificationService.Data;

public sealed class NotificationDbContext(DbContextOptions<NotificationDbContext> options) : DbContext(options)
{
    public DbSet<Notification> Notifications => Set<Notification>();
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var notification = modelBuilder.Entity<Notification>();
        notification.ToTable("notifications");
        notification.HasKey(x => x.Id);
        notification.Property(x => x.Channel).HasConversion<string>().HasMaxLength(20);
        notification.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        notification.Property(x => x.Message).HasMaxLength(500).IsRequired();
        notification.Property(x => x.LastError).HasMaxLength(1000);
        notification.HasIndex(x => new { x.EventId, x.Channel }).IsUnique();
    }
}
