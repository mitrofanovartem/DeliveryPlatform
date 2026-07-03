using DeliveryPlatform.CustomerService.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

#nullable disable

namespace DeliveryPlatform.CustomerService.Migrations;

[DbContext(typeof(CustomerDbContext))]
public partial class CustomerDbContextModelSnapshot : ModelSnapshot
{
    protected override void BuildModel(ModelBuilder modelBuilder)
    {
        modelBuilder.HasAnnotation("ProductVersion", "10.0.9");

        modelBuilder.Entity(
            "DeliveryPlatform.CustomerService.Customers.Customer",
            entity =>
            {
                entity.Property<Guid>("Id").HasColumnType("uuid");
                entity.Property<DateTimeOffset>("CreatedAt")
                    .HasColumnType("timestamp with time zone");
                entity.Property<string>("Email")
                    .IsRequired()
                    .HasMaxLength(200)
                    .HasColumnType("character varying(200)");
                entity.Property<string>("FullName")
                    .IsRequired()
                    .HasMaxLength(100)
                    .HasColumnType("character varying(100)");
                entity.Property<string>("Phone")
                    .IsRequired()
                    .HasMaxLength(30)
                    .HasColumnType("character varying(30)");

                entity.HasKey("Id");
                entity.HasIndex("Email").IsUnique();
                entity.ToTable("customers");
            }
        );
    }
}
