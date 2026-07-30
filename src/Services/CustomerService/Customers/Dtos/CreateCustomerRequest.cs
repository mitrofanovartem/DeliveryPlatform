using System.ComponentModel.DataAnnotations;

namespace DeliveryPlatform.CustomerService.Customers.Dtos;

public sealed record CreateCustomerRequest(
    [Required, StringLength(100)] string FullName,
    [Required, Phone] string Phone,
    [Required, EmailAddress] string Email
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

        if (string.IsNullOrWhiteSpace(Email))
        {
            yield return new ValidationResult("Email must not be blank", [nameof(Email)]);
        }
    }
}
