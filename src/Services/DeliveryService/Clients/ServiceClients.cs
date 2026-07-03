using System.Net.Http.Json;

namespace DeliveryPlatform.DeliveryService.Clients;

public sealed class CustomerClient(HttpClient httpClient)
{
    public async Task<bool> ExistsAsync(Guid id, CancellationToken ct) =>
        (await httpClient.GetAsync($"/api/customers/{id}", ct)).IsSuccessStatusCode;
}

public sealed class CourierClient(HttpClient httpClient)
{
    public async Task<bool> IsAvailableAsync(Guid id, CancellationToken ct) =>
        await httpClient.GetFromJsonAsync<bool>($"/api/couriers/{id}/available", ct);

    public async Task SetStatusAsync(Guid id, string status, CancellationToken ct)
    {
        var response = await httpClient.PatchAsJsonAsync(
            $"/api/couriers/{id}/status", new { Status = status }, ct);
        response.EnsureSuccessStatusCode();
    }
}
