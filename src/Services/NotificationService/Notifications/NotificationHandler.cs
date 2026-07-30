using DeliveryPlatform.Contracts.DeliveryEvents;
using DeliveryPlatform.NotificationService.Data;
using Microsoft.EntityFrameworkCore;

namespace DeliveryPlatform.NotificationService.Notifications;

public sealed class NotificationHandler(
    NotificationDbContext db,
    INotificationSender sender,
    ILogger<NotificationHandler> logger
)
{
    public async Task HandleAsync(DeliveryEventV1 deliveryEvent, CancellationToken ct)
    {
        var notifications = await db.Notifications
            .Where(notification => notification.EventId == deliveryEvent.EventId)
            .ToArrayAsync(ct);
        var existingChannels = notifications
            .Select(notification => notification.Channel)
            .ToHashSet();
        var now = DateTimeOffset.UtcNow;

        foreach (
            var channel in Enum.GetValues<NotificationChannel>()
                .Where(channel => !existingChannels.Contains(channel))
        )
        {
            db.Notifications.Add(new Notification
            {
                Id = Guid.NewGuid(),
                EventId = deliveryEvent.EventId,
                DeliveryId = deliveryEvent.DeliveryId,
                Channel = channel,
                Message = BuildMessage(deliveryEvent),
                Status = NotificationStatus.Pending,
                CreatedAt = now,
                UpdatedAt = now
            });
        }

        await db.SaveChangesAsync(ct);

        notifications = await db.Notifications
            .Where(notification =>
                notification.EventId == deliveryEvent.EventId
                && notification.Status != NotificationStatus.Sent
            )
            .ToArrayAsync(ct);

        var results = await Task.WhenAll(
            notifications.Select(notification => SendAsync(notification, ct))
        );

        foreach (var result in results)
        {
            result.Notification.Attempts++;
            result.Notification.UpdatedAt = DateTimeOffset.UtcNow;

            if (result.Error is null)
            {
                result.Notification.Status = NotificationStatus.Sent;
                result.Notification.SentAt = result.Notification.UpdatedAt;
                result.Notification.LastError = null;
            }
            else
            {
                result.Notification.Status = NotificationStatus.Failed;
                result.Notification.LastError = result.Error.Message[
                    ..Math.Min(result.Error.Message.Length, 1000)
                ];
                logger.LogWarning(
                    result.Error,
                    "{Channel} notification failed for event {EventId}",
                    result.Notification.Channel,
                    result.Notification.EventId
                );
            }
        }

        await db.SaveChangesAsync(ct);

        if (results.Any(result => result.Error is not null))
        {
            throw new InvalidOperationException(
                $"One or more channels failed for event {deliveryEvent.EventId}"
            );
        }
    }

    private async Task<SendResult> SendAsync(Notification notification, CancellationToken ct)
    {
        try
        {
            await sender.SendAsync(
                notification.Channel,
                notification.Message,
                $"{notification.EventId:N}:{notification.Channel}",
                ct
            );
            return new SendResult(notification, null);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            return new SendResult(notification, exception);
        }
    }

    private static string BuildMessage(DeliveryEventV1 deliveryEvent) =>
        $"Delivery {deliveryEvent.DeliveryId}: {deliveryEvent.EventType}, status {deliveryEvent.Status}";

    private sealed record SendResult(Notification Notification, Exception? Error);
}
