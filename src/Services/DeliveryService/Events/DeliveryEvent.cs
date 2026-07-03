namespace DeliveryPlatform.DeliveryService.Events;

public sealed record DeliveryEvent(
    Guid EventId,
    string EventType,
    Guid DeliveryId,
    Guid CustomerId,
    Guid? CourierId,
    string Status,
    DateTimeOffset OccurredAt);
