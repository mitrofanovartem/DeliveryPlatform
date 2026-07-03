namespace DeliveryPlatform.CustomerService.Customers;

public sealed class Customer
{
    public Guid Id { get; init; }

    public required string FullName { get; set; }

    public required string Phone { get; set; }

    public required string Email { get; set; }

    public DateTimeOffset CreatedAt { get; init; }
}

