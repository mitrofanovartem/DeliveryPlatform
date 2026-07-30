namespace DeliveryPlatform.CourierService.Couriers;

public sealed class Courier
{
    public Guid Id { get; init; }
    public required string FullName { get; set; }
    public required string Phone { get; set; }
    public CourierStatus Status { get; set; }
    public Guid? ActiveDeliveryId { get; set; }
    public DateTimeOffset CreatedAt { get; init; }
}

public enum CourierStatus
{
    Available,
    Busy,
    Offline
}
