using DeliveryPlatform.CourierService.Data;
using Microsoft.EntityFrameworkCore;

namespace DeliveryPlatform.CourierService.Couriers;

public interface ICourierService
{
    Task<IReadOnlyCollection<CourierResponse>> GetAllAsync(
        int skip,
        int take,
        CancellationToken cancellationToken
    );
    Task<CourierResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<CourierResponse> CreateAsync(CreateCourierRequest request, CancellationToken cancellationToken);
    Task<CourierOperationResult> ReserveAsync(
        Guid id,
        Guid deliveryId,
        CancellationToken cancellationToken
    );
    Task<CourierOperationResult> ReleaseAsync(
        Guid id,
        Guid deliveryId,
        CancellationToken cancellationToken
    );
}

public sealed class CourierService(CourierDbContext db) : ICourierService
{
    public async Task<IReadOnlyCollection<CourierResponse>> GetAllAsync(
        int skip,
        int take,
        CancellationToken ct
    ) =>
        await db.Couriers.AsNoTracking().OrderBy(x => x.FullName)
            .Skip(skip)
            .Take(take)
            .Select(x => new CourierResponse(
                x.Id,
                x.FullName,
                x.Phone,
                x.Status,
                x.ActiveDeliveryId,
                x.CreatedAt
            ))
            .ToArrayAsync(ct);

    public async Task<CourierResponse?> GetByIdAsync(Guid id, CancellationToken ct)
    {
        var courier = await db.Couriers.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
        return courier is null ? null : Map(courier);
    }

    public async Task<CourierResponse> CreateAsync(CreateCourierRequest request, CancellationToken ct)
    {
        var courier = new Courier
        {
            Id = Guid.NewGuid(),
            FullName = request.FullName.Trim(),
            Phone = request.Phone.Trim(),
            Status = CourierStatus.Available,
            ActiveDeliveryId = null,
            CreatedAt = DateTimeOffset.UtcNow
        };
        db.Couriers.Add(courier);
        await db.SaveChangesAsync(ct);
        return Map(courier);
    }

    public async Task<CourierOperationResult> ReserveAsync(
        Guid id,
        Guid deliveryId,
        CancellationToken ct
    )
    {
        var affected = await db.Couriers
            .Where(CourierReservationPolicy.CanReserve(id, deliveryId))
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(courier => courier.Status, CourierStatus.Busy)
                    .SetProperty(courier => courier.ActiveDeliveryId, deliveryId),
                ct
            );

        if (affected == 0)
        {
            var exists = await db.Couriers.AsNoTracking().AnyAsync(courier => courier.Id == id, ct);
            return new CourierOperationResult(
                exists ? CourierOperationOutcome.Conflict : CourierOperationOutcome.NotFound
            );
        }

        var reserved = await db.Couriers
            .AsNoTracking()
            .SingleAsync(courier => courier.Id == id, ct);
        return new CourierOperationResult(CourierOperationOutcome.Succeeded, Map(reserved));
    }

    public async Task<CourierOperationResult> ReleaseAsync(
        Guid id,
        Guid deliveryId,
        CancellationToken ct
    )
    {
        var affected = await db.Couriers
            .Where(CourierReservationPolicy.CanRelease(id, deliveryId))
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(courier => courier.Status, CourierStatus.Available)
                    .SetProperty(courier => courier.ActiveDeliveryId, (Guid?)null),
                ct
            );

        var courier = await db.Couriers
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == id, ct);

        if (courier is null)
        {
            return new CourierOperationResult(CourierOperationOutcome.NotFound);
        }

        if (
            affected == 0
            && (
                courier.Status != CourierStatus.Available
                || courier.ActiveDeliveryId is not null
            )
        )
        {
            return new CourierOperationResult(CourierOperationOutcome.Conflict);
        }

        return new CourierOperationResult(CourierOperationOutcome.Succeeded, Map(courier));
    }

    private static CourierResponse Map(Courier x) =>
        new(x.Id, x.FullName, x.Phone, x.Status, x.ActiveDeliveryId, x.CreatedAt);
}
