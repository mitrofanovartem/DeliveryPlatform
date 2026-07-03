namespace DeliveryPlatform.CustomerService.Customers.Dtos;

public sealed record CustomerResponse(
    Guid Id,
    string FullName,
    string Phone,
    string Email,
    DateTimeOffset CreatedAt
);

