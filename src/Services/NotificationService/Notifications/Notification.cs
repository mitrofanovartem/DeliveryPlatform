namespace DeliveryPlatform.NotificationService.Notifications;

public sealed class Notification
{
    public Guid Id { get; init; }
    public Guid EventId { get; init; }
    public Guid DeliveryId { get; init; }
    public NotificationChannel Channel { get; init; }
    public required string Message { get; init; }
    public DateTimeOffset SentAt { get; init; }
}

public enum NotificationChannel { Email, Push, Sms }

public sealed record DeliveryEvent(
    Guid EventId, string EventType, Guid DeliveryId, Guid CustomerId,
    Guid? CourierId, string Status, DateTimeOffset OccurredAt);
