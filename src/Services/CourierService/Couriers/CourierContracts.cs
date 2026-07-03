using System.ComponentModel.DataAnnotations;

namespace DeliveryPlatform.CourierService.Couriers;

public sealed record CreateCourierRequest(
    [Required, StringLength(100)] string FullName,
    [Required, Phone] string Phone
);

public sealed record UpdateCourierStatusRequest(CourierStatus Status);

public sealed record CourierResponse(
    Guid Id,
    string FullName,
    string Phone,
    CourierStatus Status,
    DateTimeOffset CreatedAt
);
