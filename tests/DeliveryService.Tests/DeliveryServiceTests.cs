using DeliveryPlatform.DeliveryService.Clients;
using DeliveryPlatform.DeliveryService.Data;
using DeliveryPlatform.DeliveryService.Deliveries;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using DeliveryManager = DeliveryPlatform.DeliveryService.Deliveries.DeliveryService;

namespace DeliveryPlatform.DeliveryService.Tests;

public sealed class DeliveryServiceTests
{
    [Fact]
    public async Task CreateIsIdempotentAndStoresEventInOutbox()
    {
        await using var db = CreateDbContext();
        var couriers = new FakeCourierClient();
        var service = CreateService(db, couriers);
        var request = CreateRequest();

        var first = await service.CreateAsync(request, CancellationToken.None);
        var second = await service.CreateAsync(request, CancellationToken.None);

        Assert.Equal(first.Id, second.Id);
        Assert.Single(await db.Deliveries.ToArrayAsync());
        Assert.Single(await db.OutboxMessages.ToArrayAsync());
    }

    [Fact]
    public async Task ReusingRequestIdWithDifferentPayloadIsRejected()
    {
        await using var db = CreateDbContext();
        var service = CreateService(db, new FakeCourierClient());
        var request = CreateRequest();
        await service.CreateAsync(request, CancellationToken.None);
        var changed = request with { Description = "Different payload" };

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.CreateAsync(changed, CancellationToken.None)
        );
    }

    [Fact]
    public async Task HappyPathUsesAllowedTransitionsAndReleasesCourier()
    {
        await using var db = CreateDbContext();
        var couriers = new FakeCourierClient();
        var service = CreateService(db, couriers);
        var delivery = await service.CreateAsync(CreateRequest(), CancellationToken.None);
        var courierId = Guid.NewGuid();

        delivery = await service.AssignAsync(
            delivery.Id,
            courierId,
            CancellationToken.None
        );
        delivery = await service.SetStatusAsync(
            delivery.Id,
            DeliveryStatus.InTransit,
            CancellationToken.None
        );
        delivery = await service.SetStatusAsync(
            delivery.Id,
            DeliveryStatus.Delivered,
            CancellationToken.None
        );

        Assert.Equal(DeliveryStatus.Delivered, delivery.Status);
        Assert.Equal((courierId, delivery.Id), couriers.LastReleased);
        Assert.Equal(4, await db.OutboxMessages.CountAsync());
    }

    [Fact]
    public async Task InvalidStatusTransitionIsRejected()
    {
        await using var db = CreateDbContext();
        var service = CreateService(db, new FakeCourierClient());
        var delivery = await service.CreateAsync(CreateRequest(), CancellationToken.None);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.SetStatusAsync(
                delivery.Id,
                DeliveryStatus.Delivered,
                CancellationToken.None
            )
        );

        Assert.Contains("not allowed", exception.Message);
    }

    [Fact]
    public async Task CourierConflictDoesNotChangeDelivery()
    {
        await using var db = CreateDbContext();
        var couriers = new FakeCourierClient
        {
            ReserveOutcome = CourierReservationOutcome.Conflict
        };
        var service = CreateService(db, couriers);
        var delivery = await service.CreateAsync(CreateRequest(), CancellationToken.None);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.AssignAsync(
                delivery.Id,
                Guid.NewGuid(),
                CancellationToken.None
            )
        );

        var persisted = await db.Deliveries.SingleAsync();
        Assert.Equal(DeliveryStatus.Created, persisted.Status);
        Assert.Null(persisted.CourierId);
    }

    private static DeliveryManager CreateService(
        DeliveryDbContext db,
        FakeCourierClient couriers
    ) =>
        new(
            db,
            new ExistingCustomerClient(),
            couriers,
            NullLogger<DeliveryManager>.Instance
        );

    private static DeliveryDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<DeliveryDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new DeliveryDbContext(options);
    }

    private static CreateDeliveryRequest CreateRequest() =>
        new(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Pickup",
            "Destination",
            "Documents"
        );

    private sealed class ExistingCustomerClient : ICustomerClient
    {
        public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken) =>
            Task.FromResult(true);
    }

    private sealed class FakeCourierClient : ICourierClient
    {
        public CourierReservationOutcome ReserveOutcome { get; init; } =
            CourierReservationOutcome.Succeeded;

        public (Guid CourierId, Guid DeliveryId)? LastReleased { get; private set; }

        public Task<CourierReservationOutcome> ReserveAsync(
            Guid courierId,
            Guid deliveryId,
            CancellationToken cancellationToken
        ) => Task.FromResult(ReserveOutcome);

        public Task<CourierReservationOutcome> ReleaseAsync(
            Guid courierId,
            Guid deliveryId,
            CancellationToken cancellationToken
        )
        {
            LastReleased = (courierId, deliveryId);
            return Task.FromResult(CourierReservationOutcome.Succeeded);
        }
    }
}
