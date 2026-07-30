using DeliveryPlatform.CourierService.Couriers;

namespace DeliveryPlatform.CourierService.Tests;

public sealed class CourierReservationPolicyTests
{
    [Fact]
    public void AvailableCourierCanBeReserved()
    {
        var courier = CreateCourier();
        var canReserve = CourierReservationPolicy
            .CanReserve(courier.Id, Guid.NewGuid())
            .Compile();

        Assert.True(canReserve(courier));
    }

    [Fact]
    public void BusyCourierCanOnlyRepeatReservationForOwningDelivery()
    {
        var deliveryId = Guid.NewGuid();
        var courier = CreateCourier(
            CourierStatus.Busy,
            deliveryId
        );
        var sameDelivery = CourierReservationPolicy
            .CanReserve(courier.Id, deliveryId)
            .Compile();
        var anotherDelivery = CourierReservationPolicy
            .CanReserve(courier.Id, Guid.NewGuid())
            .Compile();

        Assert.True(sameDelivery(courier));
        Assert.False(anotherDelivery(courier));
    }

    [Fact]
    public void CourierCanOnlyBeReleasedByOwningDelivery()
    {
        var deliveryId = Guid.NewGuid();
        var courier = CreateCourier(
            CourierStatus.Busy,
            deliveryId
        );
        var owner = CourierReservationPolicy
            .CanRelease(courier.Id, deliveryId)
            .Compile();
        var stranger = CourierReservationPolicy
            .CanRelease(courier.Id, Guid.NewGuid())
            .Compile();

        Assert.True(owner(courier));
        Assert.False(stranger(courier));
    }

    private static Courier CreateCourier(
        CourierStatus status = CourierStatus.Available,
        Guid? activeDeliveryId = null
    ) =>
        new()
        {
            Id = Guid.NewGuid(),
            FullName = "Test Courier",
            Phone = "+79990000000",
            Status = status,
            ActiveDeliveryId = activeDeliveryId,
            CreatedAt = DateTimeOffset.UtcNow
        };
}
