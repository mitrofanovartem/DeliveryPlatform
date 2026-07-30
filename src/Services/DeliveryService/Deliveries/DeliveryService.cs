using System.Text.Json;
using DeliveryPlatform.Contracts.DeliveryEvents;
using DeliveryPlatform.DeliveryService.Clients;
using DeliveryPlatform.DeliveryService.Data;
using DeliveryPlatform.DeliveryService.Events;
using Microsoft.EntityFrameworkCore;

namespace DeliveryPlatform.DeliveryService.Deliveries;

public interface IDeliveryService
{
    Task<IReadOnlyCollection<DeliveryResponse>> GetAllAsync(
        int skip,
        int take,
        CancellationToken ct
    );
    Task<DeliveryResponse?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<DeliveryResponse> CreateAsync(CreateDeliveryRequest request, CancellationToken ct);
    Task<DeliveryResponse> AssignAsync(Guid id, Guid courierId, CancellationToken ct);
    Task<DeliveryResponse> SetStatusAsync(Guid id, DeliveryStatus status, CancellationToken ct);
}

public sealed class DeliveryService(
    DeliveryDbContext db,
    ICustomerClient customers,
    ICourierClient couriers,
    ILogger<DeliveryService> logger
) : IDeliveryService
{
    public async Task<IReadOnlyCollection<DeliveryResponse>> GetAllAsync(
        int skip,
        int take,
        CancellationToken ct
    )
    {
        var deliveries = await db.Deliveries
            .AsNoTracking()
            .OrderByDescending(delivery => delivery.CreatedAt)
            .Skip(skip)
            .Take(take)
            .ToArrayAsync(ct);
        return deliveries.Select(Map).ToArray();
    }

    public async Task<DeliveryResponse?> GetByIdAsync(Guid id, CancellationToken ct)
    {
        var item = await db.Deliveries
            .AsNoTracking()
            .SingleOrDefaultAsync(delivery => delivery.Id == id, ct);
        return item is null ? null : Map(item);
    }

    public async Task<DeliveryResponse> CreateAsync(
        CreateDeliveryRequest request,
        CancellationToken ct
    )
    {
        if (request.RequestId == Guid.Empty)
        {
            throw new ArgumentException("RequestId must not be empty");
        }

        var existing = await db.Deliveries
            .AsNoTracking()
            .SingleOrDefaultAsync(delivery => delivery.RequestId == request.RequestId, ct);

        if (existing is not null)
        {
            EnsureSameRequest(existing, request);
            return Map(existing);
        }

        if (!await customers.ExistsAsync(request.CustomerId, ct))
        {
            throw new KeyNotFoundException("Customer not found");
        }

        var now = DateTimeOffset.UtcNow;
        var item = new DeliveryOrder
        {
            Id = Guid.NewGuid(),
            RequestId = request.RequestId,
            CustomerId = request.CustomerId,
            PickupAddress = request.PickupAddress.Trim(),
            DestinationAddress = request.DestinationAddress.Trim(),
            Description = request.Description.Trim(),
            Status = DeliveryStatus.Created,
            CreatedAt = now,
            UpdatedAt = now,
            Version = 0
        };

        db.Deliveries.Add(item);
        AddEvent(item, "DeliveryCreated", now);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            existing = await db.Deliveries
                .AsNoTracking()
                .SingleOrDefaultAsync(delivery => delivery.RequestId == request.RequestId, ct);

            if (existing is not null)
            {
                EnsureSameRequest(existing, request);
                return Map(existing);
            }

            throw;
        }

        return Map(item);
    }

    public async Task<DeliveryResponse> AssignAsync(
        Guid id,
        Guid courierId,
        CancellationToken ct
    )
    {
        var item = await FindAsync(id, ct);

        if (item.Status == DeliveryStatus.Assigned && item.CourierId == courierId)
        {
            return Map(item);
        }

        if (item.Status != DeliveryStatus.Created)
        {
            throw new InvalidOperationException(
                $"A courier cannot be assigned when delivery status is {item.Status}"
            );
        }

        var reservation = await couriers.ReserveAsync(courierId, item.Id, ct);
        ThrowIfReservationFailed(reservation);

        try
        {
            item.CourierId = courierId;
            item.Status = DeliveryStatus.Assigned;
            item.UpdatedAt = DateTimeOffset.UtcNow;
            item.Version++;
            AddEvent(item, "CourierAssigned", item.UpdatedAt);
            await db.SaveChangesAsync(ct);
        }
        catch
        {
            await TryCompensateReservationAsync(courierId, item.Id);
            throw;
        }

        return Map(item);
    }

    public async Task<DeliveryResponse> SetStatusAsync(
        Guid id,
        DeliveryStatus status,
        CancellationToken ct
    )
    {
        var item = await FindAsync(id, ct);

        if (item.Status == status)
        {
            await ReleaseCourierForTerminalStatusAsync(item, ct);
            return Map(item);
        }

        if (!IsAllowedTransition(item.Status, status))
        {
            throw new InvalidOperationException(
                $"Transition from {item.Status} to {status} is not allowed"
            );
        }

        item.Status = status;
        item.UpdatedAt = DateTimeOffset.UtcNow;
        item.Version++;
        AddEvent(item, "DeliveryStatusChanged", item.UpdatedAt);
        await db.SaveChangesAsync(ct);

        await ReleaseCourierForTerminalStatusAsync(item, ct);
        return Map(item);
    }

    private async Task<DeliveryOrder> FindAsync(Guid id, CancellationToken ct) =>
        await db.Deliveries.FindAsync([id], ct)
        ?? throw new KeyNotFoundException("Delivery not found");

    private void AddEvent(DeliveryOrder item, string eventType, DateTimeOffset occurredAt)
    {
        var deliveryEvent = new DeliveryEventV1(
            Guid.NewGuid(),
            eventType,
            item.Id,
            item.CustomerId,
            item.CourierId,
            item.Status.ToString(),
            occurredAt
        );

        db.OutboxMessages.Add(new OutboxMessage
        {
            Id = deliveryEvent.EventId,
            AggregateId = item.Id,
            EventType = eventType,
            Payload = JsonSerializer.Serialize(deliveryEvent),
            OccurredAt = occurredAt
        });
    }

    private async Task ReleaseCourierForTerminalStatusAsync(
        DeliveryOrder item,
        CancellationToken ct
    )
    {
        if (
            item.CourierId is not Guid courierId
            || item.Status is not (DeliveryStatus.Delivered or DeliveryStatus.Cancelled)
        )
        {
            return;
        }

        var release = await couriers.ReleaseAsync(courierId, item.Id, ct);

        if (release == CourierReservationOutcome.NotFound)
        {
            throw new KeyNotFoundException("Courier not found");
        }

        if (release == CourierReservationOutcome.Conflict)
        {
            throw new InvalidOperationException(
                "Courier is reserved by another active delivery"
            );
        }
    }

    private async Task TryCompensateReservationAsync(
        Guid courierId,
        Guid deliveryId
    )
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));

        try
        {
            await couriers.ReleaseAsync(courierId, deliveryId, timeout.Token);
        }
        catch (Exception exception)
        {
            logger.LogError(
                exception,
                "Could not compensate courier {CourierId} reservation for delivery {DeliveryId}",
                courierId,
                deliveryId
            );
        }
    }

    private static void EnsureSameRequest(
        DeliveryOrder existing,
        CreateDeliveryRequest request
    )
    {
        if (
            existing.CustomerId != request.CustomerId
            || existing.PickupAddress != request.PickupAddress.Trim()
            || existing.DestinationAddress != request.DestinationAddress.Trim()
            || existing.Description != request.Description.Trim()
        )
        {
            throw new InvalidOperationException(
                "RequestId has already been used with a different payload"
            );
        }
    }

    private static void ThrowIfReservationFailed(CourierReservationOutcome outcome)
    {
        if (outcome == CourierReservationOutcome.NotFound)
        {
            throw new KeyNotFoundException("Courier not found");
        }

        if (outcome == CourierReservationOutcome.Conflict)
        {
            throw new InvalidOperationException("Courier is not available");
        }
    }

    private static bool IsAllowedTransition(DeliveryStatus current, DeliveryStatus next) =>
        (current, next) switch
        {
            (DeliveryStatus.Created, DeliveryStatus.Cancelled) => true,
            (DeliveryStatus.Assigned, DeliveryStatus.InTransit) => true,
            (DeliveryStatus.Assigned, DeliveryStatus.Cancelled) => true,
            (DeliveryStatus.InTransit, DeliveryStatus.Delivered) => true,
            (DeliveryStatus.InTransit, DeliveryStatus.Cancelled) => true,
            _ => false
        };

    private static DeliveryResponse Map(DeliveryOrder delivery) =>
        new(
            delivery.Id,
            delivery.RequestId,
            delivery.CustomerId,
            delivery.CourierId,
            delivery.PickupAddress,
            delivery.DestinationAddress,
            delivery.Description,
            delivery.Status,
            delivery.CreatedAt,
            delivery.UpdatedAt,
            delivery.Version
        );
}
