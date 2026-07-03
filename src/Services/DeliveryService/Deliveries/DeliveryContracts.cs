using System.ComponentModel.DataAnnotations;

namespace DeliveryPlatform.DeliveryService.Deliveries;

public sealed record CreateDeliveryRequest(
    Guid CustomerId,
    [Required, StringLength(300)] string PickupAddress,
    [Required, StringLength(300)] string DestinationAddress,
    [Required, StringLength(500)] string Description);

public sealed record AssignCourierRequest(Guid CourierId);
public sealed record UpdateDeliveryStatusRequest(DeliveryStatus Status);
public sealed record DeliveryResponse(
    Guid Id, Guid CustomerId, Guid? CourierId, string PickupAddress,
    string DestinationAddress, string Description, DeliveryStatus Status,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);
