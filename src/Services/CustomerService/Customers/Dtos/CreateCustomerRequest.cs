using System.ComponentModel.DataAnnotations;

namespace DeliveryPlatform.CustomerService.Customers.Dtos;

public sealed record CreateCustomerRequest(
    [Required, StringLength(100)] string FullName,
    [Required, Phone] string Phone,
    [Required, EmailAddress] string Email
);

