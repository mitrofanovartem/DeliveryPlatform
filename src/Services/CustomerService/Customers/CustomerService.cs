using DeliveryPlatform.CustomerService.Customers.Dtos;
using DeliveryPlatform.CustomerService.Data;
using Microsoft.EntityFrameworkCore;

namespace DeliveryPlatform.CustomerService.Customers;

public sealed class CustomerService(CustomerDbContext dbContext) : ICustomerService
{
    public async Task<IReadOnlyCollection<CustomerResponse>> GetAllAsync(
        int skip,
        int take,
        CancellationToken cancellationToken
    )
    {
        return await dbContext.Customers
            .AsNoTracking()
            .OrderBy(customer => customer.CreatedAt)
            .Skip(skip)
            .Take(take)
            .Select(customer => new CustomerResponse(
                customer.Id,
                customer.FullName,
                customer.Phone,
                customer.Email,
                customer.CreatedAt
            ))
            .ToArrayAsync(cancellationToken);
    }

    public async Task<CustomerResponse?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken
    )
    {
        var customer = await dbContext.Customers
            .AsNoTracking()
            .SingleOrDefaultAsync(customer => customer.Id == id, cancellationToken);

        return customer is null ? null : ToResponse(customer);
    }

    public async Task<CustomerResponse> CreateAsync(
        CreateCustomerRequest request,
        CancellationToken cancellationToken
    )
    {
        var customer = new Customer
        {
            Id = Guid.NewGuid(),
            FullName = request.FullName.Trim(),
            Phone = request.Phone.Trim(),
            Email = request.Email.Trim().ToLowerInvariant(),
            CreatedAt = DateTimeOffset.UtcNow
        };

        dbContext.Customers.Add(customer);
        await dbContext.SaveChangesAsync(cancellationToken);

        return ToResponse(customer);
    }

    public async Task<CustomerResponse?> UpdateAsync(
        Guid id,
        UpdateCustomerRequest request,
        CancellationToken cancellationToken
    )
    {
        var customer = await dbContext.Customers.FindAsync([id], cancellationToken);

        if (customer is null)
        {
            return null;
        }

        if (request.FullName is not null)
        {
            customer.FullName = request.FullName.Trim();
        }

        if (request.Phone is not null)
        {
            customer.Phone = request.Phone.Trim();
        }

        if (request.Email is not null)
        {
            customer.Email = request.Email.Trim().ToLowerInvariant();
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return ToResponse(customer);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var customer = await dbContext.Customers.FindAsync([id], cancellationToken);

        if (customer is null)
        {
            return false;
        }

        dbContext.Customers.Remove(customer);
        await dbContext.SaveChangesAsync(cancellationToken);

        return true;
    }

    private static CustomerResponse ToResponse(Customer customer)
    {
        return new CustomerResponse(
            customer.Id,
            customer.FullName,
            customer.Phone,
            customer.Email,
            customer.CreatedAt
        );
    }
}
