using System.ComponentModel.DataAnnotations;
using DeliveryPlatform.CustomerService.Customers.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace DeliveryPlatform.CustomerService.Customers;

[ApiController]
[Route("api/customers")]
public sealed class CustomerController(ICustomerService customerService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyCollection<CustomerResponse>>> GetAll(
        CancellationToken cancellationToken,
        [FromQuery, Range(1, 1_000_000)] int page = 1,
        [FromQuery, Range(1, 200)] int pageSize = 50
    )
    {
        return Ok(
            await customerService.GetAllAsync(
                (page - 1) * pageSize,
                pageSize,
                cancellationToken
            )
        );
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<CustomerResponse>> GetById(
        Guid id,
        CancellationToken cancellationToken
    )
    {
        var customer = await customerService.GetByIdAsync(id, cancellationToken);

        return customer is null ? NotFound() : Ok(customer);
    }

    [HttpPost]
    public async Task<ActionResult<CustomerResponse>> Create(
        CreateCustomerRequest request,
        CancellationToken cancellationToken
    )
    {
        var customer = await customerService.CreateAsync(request, cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = customer.Id }, customer);
    }

    [HttpPatch("{id:guid}")]
    public async Task<ActionResult<CustomerResponse>> Update(
        Guid id,
        UpdateCustomerRequest request,
        CancellationToken cancellationToken
    )
    {
        var customer = await customerService.UpdateAsync(id, request, cancellationToken);

        return customer is null ? NotFound() : Ok(customer);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        return await customerService.DeleteAsync(id, cancellationToken)
            ? NoContent()
            : NotFound();
    }
}
