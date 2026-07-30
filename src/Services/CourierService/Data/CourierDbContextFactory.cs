using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace DeliveryPlatform.CourierService.Data;

public sealed class CourierDbContextFactory
    : IDesignTimeDbContextFactory<CourierDbContext>
{
    public CourierDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("ConnectionStrings__Postgres")
            ?? "Host=localhost;Port=5435;Database=courier_service_db;Username=postgres;Password=delivery";
        var options = new DbContextOptionsBuilder<CourierDbContext>()
            .UseNpgsql(connectionString)
            .Options;
        return new CourierDbContext(options);
    }
}
