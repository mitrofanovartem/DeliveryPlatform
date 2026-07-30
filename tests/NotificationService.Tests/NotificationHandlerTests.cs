using DeliveryPlatform.Contracts.DeliveryEvents;
using DeliveryPlatform.NotificationService.Data;
using DeliveryPlatform.NotificationService.Notifications;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace DeliveryPlatform.NotificationService.Tests;

public sealed class NotificationHandlerTests
{
    [Fact]
    public async Task EventCreatesThreeNotificationsAndIsIdempotent()
    {
        var options = new DbContextOptionsBuilder<NotificationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var db = new NotificationDbContext(options);
        var sender = new RecordingNotificationSender();
        var handler = new NotificationHandler(
            db,
            sender,
            NullLogger<NotificationHandler>.Instance
        );
        var deliveryEvent = new DeliveryEventV1(
            Guid.NewGuid(), "DeliveryCreated", Guid.NewGuid(), Guid.NewGuid(),
            null, "Created", DateTimeOffset.UtcNow);

        await handler.HandleAsync(deliveryEvent, CancellationToken.None);
        await handler.HandleAsync(deliveryEvent, CancellationToken.None);

        Assert.Equal(3, await db.Notifications.CountAsync());
        Assert.Equal(3, await db.Notifications.Select(x => x.Channel).Distinct().CountAsync());
        Assert.All(
            await db.Notifications.ToArrayAsync(),
            notification => Assert.Equal(NotificationStatus.Sent, notification.Status)
        );
        Assert.Equal(3, sender.Sent.Count);
    }

    private sealed class RecordingNotificationSender : INotificationSender
    {
        public List<string> Sent { get; } = [];

        public Task SendAsync(
            NotificationChannel channel,
            string message,
            string idempotencyKey,
            CancellationToken cancellationToken
        )
        {
            Sent.Add(idempotencyKey);
            return Task.CompletedTask;
        }
    }
}
