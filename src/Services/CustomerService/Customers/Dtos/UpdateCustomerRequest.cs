using System.ComponentModel.DataAnnotations;

namespace DeliveryPlatform.CustomerService.Customers.Dtos;

public sealed record UpdateCustomerRequest(
    [StringLength(100)] string? FullName,
    [Phone] string? Phone,
    [EmailAddress] string? Email
);

