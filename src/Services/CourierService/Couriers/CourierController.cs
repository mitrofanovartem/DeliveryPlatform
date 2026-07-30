using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;

namespace DeliveryPlatform.CourierService.Couriers;

[ApiController]
[Route("api/couriers")]
public sealed class CourierController(ICourierService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyCollection<CourierResponse>>> GetAll(
        CancellationToken ct,
        [FromQuery, Range(1, 1_000_000)] int page = 1,
        [FromQuery, Range(1, 200)] int pageSize = 50
    ) =>
        Ok(await service.GetAllAsync((page - 1) * pageSize, pageSize, ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<CourierResponse>> GetById(Guid id, CancellationToken ct)
    {
        var courier = await service.GetByIdAsync(id, ct);
        return courier is null ? NotFound() : Ok(courier);
    }

    [HttpPost]
    public async Task<ActionResult<CourierResponse>> Create(CreateCourierRequest request, CancellationToken ct)
    {
        var courier = await service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = courier.Id }, courier);
    }

    [HttpPost("{id:guid}/reserve")]
    public async Task<ActionResult<CourierResponse>> Reserve(
        Guid id,
        CourierReservationRequest request,
        CancellationToken ct)
    {
        var result = await service.ReserveAsync(id, request.DeliveryId, ct);
        return ToActionResult(result, "Courier is already reserved");
    }

    [HttpPost("{id:guid}/release")]
    public async Task<ActionResult<CourierResponse>> Release(
        Guid id,
        CourierReservationRequest request,
        CancellationToken ct)
    {
        var result = await service.ReleaseAsync(id, request.DeliveryId, ct);
        return ToActionResult(result, "Courier belongs to another active delivery");
    }

    private ActionResult<CourierResponse> ToActionResult(
        CourierOperationResult result,
        string conflictMessage
    )
    {
        return result.Outcome switch
        {
            CourierOperationOutcome.Succeeded => Ok(result.Courier),
            CourierOperationOutcome.NotFound => NotFound(),
            _ => Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = conflictMessage
            })
        };
    }
}
