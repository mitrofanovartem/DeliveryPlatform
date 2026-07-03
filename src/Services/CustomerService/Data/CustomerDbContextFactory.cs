using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace DeliveryPlatform.CustomerService.Data;

public sealed class CustomerDbContextFactory : IDesignTimeDbContextFactory<CustomerDbContext>
{
    public CustomerDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<CustomerDbContext>()
            .UseNpgsql(
                "Host=localhost;Port=5435;Database=customer_service_db;Username=postgres;Password=delivery"
            )
            .Options;

        return new CustomerDbContext(options);
    }
}
