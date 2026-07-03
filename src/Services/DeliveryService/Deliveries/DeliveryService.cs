using DeliveryPlatform.DeliveryService.Clients;
using DeliveryPlatform.DeliveryService.Data;
using DeliveryPlatform.DeliveryService.Events;
using Microsoft.EntityFrameworkCore;

namespace DeliveryPlatform.DeliveryService.Deliveries;

public interface IDeliveryService
{
    Task<IReadOnlyCollection<DeliveryResponse>> GetAllAsync(CancellationToken ct);
    Task<DeliveryResponse?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<DeliveryResponse> CreateAsync(CreateDeliveryRequest request, CancellationToken ct);
    Task<DeliveryResponse> AssignAsync(Guid id, Guid courierId, CancellationToken ct);
    Task<DeliveryResponse> SetStatusAsync(Guid id, DeliveryStatus status, CancellationToken ct);
}

public sealed class DeliveryService(
    DeliveryDbContext db, CustomerClient customers, CourierClient couriers,
    IDeliveryEventProducer events) : IDeliveryService
{
    public async Task<IReadOnlyCollection<DeliveryResponse>> GetAllAsync(CancellationToken ct) =>
        await db.Deliveries.AsNoTracking().OrderByDescending(x => x.CreatedAt)
            .Select(x => new DeliveryResponse(x.Id, x.CustomerId, x.CourierId, x.PickupAddress,
                x.DestinationAddress, x.Description, x.Status, x.CreatedAt, x.UpdatedAt))
            .ToArrayAsync(ct);

    public async Task<DeliveryResponse?> GetByIdAsync(Guid id, CancellationToken ct)
    {
        var item = await db.Deliveries.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
        return item is null ? null : Map(item);
    }

    public async Task<DeliveryResponse> CreateAsync(CreateDeliveryRequest request, CancellationToken ct)
    {
        if (!await customers.ExistsAsync(request.CustomerId, ct))
            throw new KeyNotFoundException("Customer not found");
        var now = DateTimeOffset.UtcNow;
        var item = new DeliveryOrder
        {
            Id = Guid.NewGuid(), CustomerId = request.CustomerId,
            PickupAddress = request.PickupAddress.Trim(),
            DestinationAddress = request.DestinationAddress.Trim(),
            Description = request.Description.Trim(), Status = DeliveryStatus.Created,
            CreatedAt = now, UpdatedAt = now
        };
        db.Deliveries.Add(item);
        await db.SaveChangesAsync(ct);
        await PublishAsync(item, "DeliveryCreated", ct);
        return Map(item);
    }

    public async Task<DeliveryResponse> AssignAsync(Guid id, Guid courierId, CancellationToken ct)
    {
        var item = await FindAsync(id, ct);
        if (!await couriers.IsAvailableAsync(courierId, ct))
            throw new InvalidOperationException("Courier is not available");
        item.CourierId = courierId;
        item.Status = DeliveryStatus.Assigned;
        item.UpdatedAt = DateTimeOffset.UtcNow;
        await couriers.SetStatusAsync(courierId, "Busy", ct);
        await db.SaveChangesAsync(ct);
        await PublishAsync(item, "CourierAssigned", ct);
        return Map(item);
    }

    public async Task<DeliveryResponse> SetStatusAsync(Guid id, DeliveryStatus status, CancellationToken ct)
    {
        var item = await FindAsync(id, ct);
        item.Status = status;
        item.UpdatedAt = DateTimeOffset.UtcNow;
        if (item.CourierId is Guid courierId && status is DeliveryStatus.Delivered or DeliveryStatus.Cancelled)
            await couriers.SetStatusAsync(courierId, "Available", ct);
        await db.SaveChangesAsync(ct);
        await PublishAsync(item, "DeliveryStatusChanged", ct);
        return Map(item);
    }

    private async Task<DeliveryOrder> FindAsync(Guid id, CancellationToken ct) =>
        await db.Deliveries.FindAsync([id], ct) ?? throw new KeyNotFoundException("Delivery not found");

    private Task PublishAsync(DeliveryOrder item, string type, CancellationToken ct) =>
        events.PublishAsync(new DeliveryEvent(Guid.NewGuid(), type, item.Id, item.CustomerId,
            item.CourierId, item.Status.ToString(), DateTimeOffset.UtcNow), ct);

    private static DeliveryResponse Map(DeliveryOrder x) =>
        new(x.Id, x.CustomerId, x.CourierId, x.PickupAddress, x.DestinationAddress,
            x.Description, x.Status, x.CreatedAt, x.UpdatedAt);
}
