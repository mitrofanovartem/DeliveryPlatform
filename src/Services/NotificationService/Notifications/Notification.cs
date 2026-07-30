namespace DeliveryPlatform.NotificationService.Notifications;

public sealed class Notification
{
    public Guid Id { get; init; }
    public Guid EventId { get; init; }
    public Guid DeliveryId { get; init; }
    public NotificationChannel Channel { get; init; }
    public required string Message { get; init; }
    public NotificationStatus Status { get; set; }
    public int Attempts { get; set; }
    public string? LastError { get; set; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; set; }
    public DateTimeOffset? SentAt { get; set; }
}

public enum NotificationChannel { Email, Push, Sms }

public enum NotificationStatus { Pending, Sent, Failed }
