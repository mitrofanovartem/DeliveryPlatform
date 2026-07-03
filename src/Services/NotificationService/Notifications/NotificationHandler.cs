using DeliveryPlatform.NotificationService.Data;
using Microsoft.EntityFrameworkCore;

namespace DeliveryPlatform.NotificationService.Notifications;

public sealed class NotificationHandler(NotificationDbContext db, ILogger<NotificationHandler> logger)
{
    public async Task HandleAsync(DeliveryEvent deliveryEvent, CancellationToken ct)
    {
        var existing = await db.Notifications
            .Where(x => x.EventId == deliveryEvent.EventId)
            .Select(x => x.Channel)
            .ToArrayAsync(ct);
        var channels = Enum.GetValues<NotificationChannel>().Except(existing).ToArray();
        var sendTasks = channels.Select(channel => SendAsync(channel, deliveryEvent, ct));
        var notifications = await Task.WhenAll(sendTasks);
        db.Notifications.AddRange(notifications);
        await db.SaveChangesAsync(ct);
    }

    private async Task<Notification> SendAsync(
        NotificationChannel channel, DeliveryEvent deliveryEvent, CancellationToken ct)
    {
        await Task.Delay(30, ct);
        var message = $"Delivery {deliveryEvent.DeliveryId}: {deliveryEvent.EventType}, status {deliveryEvent.Status}";
        logger.LogInformation("{Channel} notification sent for delivery {DeliveryId}",
            channel, deliveryEvent.DeliveryId);
        return new Notification
        {
            Id = Guid.NewGuid(), EventId = deliveryEvent.EventId,
            DeliveryId = deliveryEvent.DeliveryId, Channel = channel,
            Message = message, SentAt = DateTimeOffset.UtcNow
        };
    }
}
