using DeliveryPlatform.CustomerService.Customers;
using Microsoft.EntityFrameworkCore;

namespace DeliveryPlatform.CustomerService.Data;

public sealed class CustomerDbContext(DbContextOptions<CustomerDbContext> options)
    : DbContext(options)
{
    public DbSet<Customer> Customers => Set<Customer>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var customer = modelBuilder.Entity<Customer>();

        customer.ToTable("customers");
        customer.HasKey(x => x.Id);
        customer.Property(x => x.FullName).HasMaxLength(100).IsRequired();
        customer.Property(x => x.Phone).HasMaxLength(30).IsRequired();
        customer.Property(x => x.Email).HasMaxLength(200).IsRequired();
        customer.HasIndex(x => x.Email).IsUnique();
    }
}
