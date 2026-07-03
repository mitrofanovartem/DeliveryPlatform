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
        var handler = new NotificationHandler(db, NullLogger<NotificationHandler>.Instance);
        var deliveryEvent = new DeliveryEvent(
            Guid.NewGuid(), "DeliveryCreated", Guid.NewGuid(), Guid.NewGuid(),
            null, "Created", DateTimeOffset.UtcNow);

        await handler.HandleAsync(deliveryEvent, CancellationToken.None);
        await handler.HandleAsync(deliveryEvent, CancellationToken.None);

        Assert.Equal(3, await db.Notifications.CountAsync());
        Assert.Equal(3, await db.Notifications.Select(x => x.Channel).Distinct().CountAsync());
    }
}
