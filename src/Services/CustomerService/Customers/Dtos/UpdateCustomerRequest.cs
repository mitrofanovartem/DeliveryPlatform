using System.ComponentModel.DataAnnotations;

namespace DeliveryPlatform.CustomerService.Customers.Dtos;

public sealed record UpdateCustomerRequest(
    [StringLength(100)] string? FullName,
    [Phone] string? Phone,
    [EmailAddress] string? Email
) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (FullName is not null && string.IsNullOrWhiteSpace(FullName))
        {
            yield return new ValidationResult(
                "FullName must not be blank",
                [nameof(FullName)]
            );
        }

        if (Phone is not null && string.IsNullOrWhiteSpace(Phone))
        {
            yield return new ValidationResult("Phone must not be blank", [nameof(Phone)]);
        }

        if (Email is not null && string.IsNullOrWhiteSpace(Email))
        {
            yield return new ValidationResult("Email must not be blank", [nameof(Email)]);
        }
    }
}
