using System.Linq.Expressions;

namespace DeliveryPlatform.CourierService.Couriers;

public static class CourierReservationPolicy
{
    public static Expression<Func<Courier, bool>> CanReserve(
        Guid courierId,
        Guid deliveryId
    ) =>
        courier =>
            courier.Id == courierId
            && (
                courier.Status == CourierStatus.Available
                || (
                    courier.Status == CourierStatus.Busy
                    && courier.ActiveDeliveryId == deliveryId
                )
            );

    public static Expression<Func<Courier, bool>> CanRelease(
        Guid courierId,
        Guid deliveryId
    ) =>
        courier => courier.Id == courierId && courier.ActiveDeliveryId == deliveryId;
}
