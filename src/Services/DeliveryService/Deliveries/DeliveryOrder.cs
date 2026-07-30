namespace DeliveryPlatform.DeliveryService.Deliveries;

public sealed class DeliveryOrder
{
    public Guid Id { get; init; }
    public Guid RequestId { get; init; }
    public Guid CustomerId { get; init; }
    public Guid? CourierId { get; set; }
    public required string PickupAddress { get; set; }
    public required string DestinationAddress { get; set; }
    public required string Description { get; set; }
    public DeliveryStatus Status { get; set; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; set; }
    public int Version { get; set; }
}

public enum DeliveryStatus { Created, Assigned, InTransit, Delivered, Cancelled }
