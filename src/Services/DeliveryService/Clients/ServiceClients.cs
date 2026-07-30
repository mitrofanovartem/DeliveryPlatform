using System.Net.Http.Json;

namespace DeliveryPlatform.DeliveryService.Clients;

public interface ICustomerClient
{
    Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken);
}

public sealed class CustomerClient(HttpClient httpClient) : ICustomerClient
{
    public async Task<bool> ExistsAsync(Guid id, CancellationToken ct)
    {
        using var response = await httpClient.GetAsync($"/api/customers/{id}", ct);

        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return false;
        }

        response.EnsureSuccessStatusCode();
        return true;
    }
}

public enum CourierReservationOutcome
{
    Succeeded,
    NotFound,
    Conflict
}

public interface ICourierClient
{
    Task<CourierReservationOutcome> ReserveAsync(
        Guid courierId,
        Guid deliveryId,
        CancellationToken cancellationToken
    );

    Task<CourierReservationOutcome> ReleaseAsync(
        Guid courierId,
        Guid deliveryId,
        CancellationToken cancellationToken
    );
}

public sealed class CourierClient(HttpClient httpClient) : ICourierClient
{
    public Task<CourierReservationOutcome> ReserveAsync(
        Guid courierId,
        Guid deliveryId,
        CancellationToken ct
    ) => SendAsync($"/api/couriers/{courierId}/reserve", deliveryId, ct);

    public Task<CourierReservationOutcome> ReleaseAsync(
        Guid courierId,
        Guid deliveryId,
        CancellationToken ct
    ) => SendAsync($"/api/couriers/{courierId}/release", deliveryId, ct);

    private async Task<CourierReservationOutcome> SendAsync(
        string path,
        Guid deliveryId,
        CancellationToken ct
    )
    {
        using var response = await httpClient.PostAsJsonAsync(path, new { DeliveryId = deliveryId }, ct);

        return response.StatusCode switch
        {
            System.Net.HttpStatusCode.NotFound => CourierReservationOutcome.NotFound,
            System.Net.HttpStatusCode.Conflict => CourierReservationOutcome.Conflict,
            _ when response.IsSuccessStatusCode => CourierReservationOutcome.Succeeded,
            _ => throw new HttpRequestException(
                $"Courier service returned {(int)response.StatusCode}",
                null,
                response.StatusCode
            )
        };
    }
}
