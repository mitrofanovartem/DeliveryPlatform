using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;

namespace DeliveryPlatform.DeliveryService.Deliveries;

[ApiController]
[Route("api/deliveries")]
public sealed class DeliveryController(IDeliveryService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyCollection<DeliveryResponse>>> GetAll(
        CancellationToken ct,
        [FromQuery, Range(1, 1_000_000)] int page = 1,
        [FromQuery, Range(1, 200)] int pageSize = 50
    ) =>
        Ok(await service.GetAllAsync((page - 1) * pageSize, pageSize, ct));
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<DeliveryResponse>> GetById(Guid id, CancellationToken ct)
    {
        var item = await service.GetByIdAsync(id, ct);
        return item is null ? NotFound() : Ok(item);
    }
    [HttpPost]
    public async Task<ActionResult<DeliveryResponse>> Create(CreateDeliveryRequest request, CancellationToken ct)
    {
        var item = await service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = item.Id }, item);
    }
    [HttpPost("{id:guid}/assign")]
    public Task<DeliveryResponse> Assign(Guid id, AssignCourierRequest request, CancellationToken ct) =>
        service.AssignAsync(id, request.CourierId, ct);
    [HttpPatch("{id:guid}/status")]
    public Task<DeliveryResponse> SetStatus(Guid id, UpdateDeliveryStatusRequest request, CancellationToken ct) =>
        service.SetStatusAsync(id, request.Status, ct);
}
