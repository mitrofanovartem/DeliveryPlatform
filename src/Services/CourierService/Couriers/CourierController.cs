using Microsoft.AspNetCore.Mvc;

namespace DeliveryPlatform.CourierService.Couriers;

[ApiController]
[Route("api/couriers")]
public sealed class CourierController(ICourierService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyCollection<CourierResponse>>> GetAll(CancellationToken ct) =>
        Ok(await service.GetAllAsync(ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<CourierResponse>> GetById(Guid id, CancellationToken ct)
    {
        var courier = await service.GetByIdAsync(id, ct);
        return courier is null ? NotFound() : Ok(courier);
    }

    [HttpGet("{id:guid}/available")]
    public Task<bool> IsAvailable(Guid id, CancellationToken ct) => service.IsAvailableAsync(id, ct);

    [HttpPost]
    public async Task<ActionResult<CourierResponse>> Create(CreateCourierRequest request, CancellationToken ct)
    {
        var courier = await service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = courier.Id }, courier);
    }

    [HttpPatch("{id:guid}/status")]
    public async Task<ActionResult<CourierResponse>> SetStatus(
        Guid id,
        UpdateCourierStatusRequest request,
        CancellationToken ct)
    {
        var courier = await service.SetStatusAsync(id, request.Status, ct);
        return courier is null ? NotFound() : Ok(courier);
    }
}
