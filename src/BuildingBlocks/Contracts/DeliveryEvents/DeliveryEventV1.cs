namespace DeliveryPlatform.Contracts.DeliveryEvents;

public sealed record DeliveryEventV1(
    Guid EventId,
    string EventType,
    Guid DeliveryId,
    Guid CustomerId,
    Guid? CourierId,
    string Status,
    DateTimeOffset OccurredAt
)
{
    public const int CurrentSchemaVersion = 1;

    public int SchemaVersion { get; init; } = CurrentSchemaVersion;
}
