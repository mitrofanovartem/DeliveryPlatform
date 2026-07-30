using System.ComponentModel.DataAnnotations;

namespace DeliveryPlatform.DeliveryService.Deliveries;

public sealed record CreateDeliveryRequest(
    Guid RequestId,
    Guid CustomerId,
    [Required, StringLength(300)] string PickupAddress,
    [Required, StringLength(300)] string DestinationAddress,
    [Required, StringLength(500)] string Description
) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (RequestId == Guid.Empty)
        {
            yield return new ValidationResult(
                "RequestId must not be empty",
                [nameof(RequestId)]
            );
        }

        if (CustomerId == Guid.Empty)
        {
            yield return new ValidationResult(
                "CustomerId must not be empty",
                [nameof(CustomerId)]
            );
        }

        if (string.IsNullOrWhiteSpace(PickupAddress))
        {
            yield return new ValidationResult(
                "PickupAddress must not be blank",
                [nameof(PickupAddress)]
            );
        }

        if (string.IsNullOrWhiteSpace(DestinationAddress))
        {
            yield return new ValidationResult(
                "DestinationAddress must not be blank",
                [nameof(DestinationAddress)]
            );
        }

        if (string.IsNullOrWhiteSpace(Description))
        {
            yield return new ValidationResult(
                "Description must not be blank",
                [nameof(Description)]
            );
        }
    }
}

public sealed record AssignCourierRequest(Guid CourierId) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (CourierId == Guid.Empty)
        {
            yield return new ValidationResult(
                "CourierId must not be empty",
                [nameof(CourierId)]
            );
        }
    }
}

public sealed record UpdateDeliveryStatusRequest(DeliveryStatus Status) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!Enum.IsDefined(Status))
        {
            yield return new ValidationResult("Status is invalid", [nameof(Status)]);
        }
    }
}
public sealed record DeliveryResponse(
    Guid Id, Guid RequestId, Guid CustomerId, Guid? CourierId, string PickupAddress,
    string DestinationAddress, string Description, DeliveryStatus Status,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt, int Version);
