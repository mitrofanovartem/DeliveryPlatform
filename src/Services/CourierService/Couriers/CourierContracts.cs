using System.ComponentModel.DataAnnotations;

namespace DeliveryPlatform.CourierService.Couriers;

public sealed record CreateCourierRequest(
    [Required, StringLength(100)] string FullName,
    [Required, Phone] string Phone
) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(FullName))
        {
            yield return new ValidationResult(
                "FullName must not be blank",
                [nameof(FullName)]
            );
        }

        if (string.IsNullOrWhiteSpace(Phone))
        {
            yield return new ValidationResult("Phone must not be blank", [nameof(Phone)]);
        }
    }
}

public sealed record CourierReservationRequest(Guid DeliveryId) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (DeliveryId == Guid.Empty)
        {
            yield return new ValidationResult(
                "DeliveryId must not be empty",
                [nameof(DeliveryId)]
            );
        }
    }
}

public enum CourierOperationOutcome
{
    Succeeded,
    NotFound,
    Conflict
}

public sealed record CourierOperationResult(
    CourierOperationOutcome Outcome,
    CourierResponse? Courier = null
);

public sealed record CourierResponse(
    Guid Id,
    string FullName,
    string Phone,
    CourierStatus Status,
    Guid? ActiveDeliveryId,
    DateTimeOffset CreatedAt
);
