using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace DeliveryPlatform.DeliveryService.Data;

public sealed class DeliveryDbContextFactory
    : IDesignTimeDbContextFactory<DeliveryDbContext>
{
    public DeliveryDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("ConnectionStrings__Postgres")
            ?? "Host=localhost;Port=5435;Database=delivery_service_db;Username=postgres;Password=delivery";
        var options = new DbContextOptionsBuilder<DeliveryDbContext>()
            .UseNpgsql(connectionString)
            .Options;
        return new DeliveryDbContext(options);
    }
}
