using DeliveryPlatform.CourierService.Data;
using Microsoft.EntityFrameworkCore;

namespace DeliveryPlatform.CourierService.Couriers;

public interface ICourierService
{
    Task<IReadOnlyCollection<CourierResponse>> GetAllAsync(CancellationToken cancellationToken);
    Task<CourierResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<CourierResponse> CreateAsync(CreateCourierRequest request, CancellationToken cancellationToken);
    Task<CourierResponse?> SetStatusAsync(Guid id, CourierStatus status, CancellationToken cancellationToken);
    Task<bool> IsAvailableAsync(Guid id, CancellationToken cancellationToken);
}

public sealed class CourierService(CourierDbContext db) : ICourierService
{
    public async Task<IReadOnlyCollection<CourierResponse>> GetAllAsync(CancellationToken ct) =>
        await db.Couriers.AsNoTracking().OrderBy(x => x.FullName)
            .Select(x => new CourierResponse(x.Id, x.FullName, x.Phone, x.Status, x.CreatedAt))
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
            CreatedAt = DateTimeOffset.UtcNow
        };
        db.Couriers.Add(courier);
        await db.SaveChangesAsync(ct);
        return Map(courier);
    }

    public async Task<CourierResponse?> SetStatusAsync(Guid id, CourierStatus status, CancellationToken ct)
    {
        var courier = await db.Couriers.FindAsync([id], ct);
        if (courier is null) return null;
        courier.Status = status;
        await db.SaveChangesAsync(ct);
        return Map(courier);
    }

    public Task<bool> IsAvailableAsync(Guid id, CancellationToken ct) =>
        db.Couriers.AnyAsync(x => x.Id == id && x.Status == CourierStatus.Available, ct);

    private static CourierResponse Map(Courier x) =>
        new(x.Id, x.FullName, x.Phone, x.Status, x.CreatedAt);
}
