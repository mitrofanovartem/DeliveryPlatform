namespace DeliveryPlatform.NotificationService.Notifications;

public interface INotificationSender
{
    Task SendAsync(
        NotificationChannel channel,
        string message,
        string idempotencyKey,
        CancellationToken cancellationToken
    );
}

public sealed class LoggingNotificationSender(
    ILogger<LoggingNotificationSender> logger
) : INotificationSender
{
    public async Task SendAsync(
        NotificationChannel channel,
        string message,
        string idempotencyKey,
        CancellationToken ct
    )
    {
        await Task.Delay(30, ct);
        logger.LogInformation(
            "{Channel} notification accepted with idempotency key {IdempotencyKey}: {Message}",
            channel,
            idempotencyKey,
            message
        );
    }
}
