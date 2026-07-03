using DeliveryPlatform.CustomerService.Customers.Dtos;
using DeliveryPlatform.CustomerService.Data;
using Microsoft.EntityFrameworkCore;
using CustomerManager = DeliveryPlatform.CustomerService.Customers.CustomerService;

namespace DeliveryPlatform.CustomerService.Tests;

public sealed class CustomerServiceTests
{
    [Fact]
    public async Task CreateStoresCustomerAndReturnsResponse()
    {
        await using var dbContext = CreateDbContext();
        var service = new CustomerManager(dbContext);
        var request = new CreateCustomerRequest(
            "Artem Mitrofanov",
            "+79991234567",
            "ARTEM@example.com"
        );

        var created = await service.CreateAsync(request, CancellationToken.None);
        var found = await service.GetByIdAsync(created.Id, CancellationToken.None);

        Assert.NotNull(found);
        Assert.Equal("artem@example.com", found.Email);
        Assert.Equal(created.Id, found.Id);
    }

    [Fact]
    public async Task DeleteReturnsFalseWhenCustomerDoesNotExist()
    {
        await using var dbContext = CreateDbContext();
        var service = new CustomerManager(dbContext);

        var deleted = await service.DeleteAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.False(deleted);
    }

    private static CustomerDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<CustomerDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new CustomerDbContext(options);
    }
}
