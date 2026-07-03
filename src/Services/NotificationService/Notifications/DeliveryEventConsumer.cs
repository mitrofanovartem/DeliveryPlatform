using System.Text.Json;
using Confluent.Kafka;

namespace DeliveryPlatform.NotificationService.Notifications;

public sealed class DeliveryEventConsumer(
    IConfiguration configuration,
    IServiceScopeFactory scopeFactory,
    ILogger<DeliveryEventConsumer> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var config = new ConsumerConfig
        {
            BootstrapServers = configuration["Kafka:BootstrapServers"],
            GroupId = configuration["Kafka:GroupId"],
            AutoOffsetReset = AutoOffsetReset.Earliest,
            EnableAutoCommit = false
        };
        using var consumer = new ConsumerBuilder<string, string>(config).Build();
        consumer.Subscribe(configuration["Kafka:Topic"]);
        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                var result = consumer.Consume(stoppingToken);
                var deliveryEvent = JsonSerializer.Deserialize<DeliveryEvent>(result.Message.Value)
                    ?? throw new InvalidOperationException("Kafka event is empty");
                try
                {
                    await HandleWithRetryAsync(deliveryEvent, stoppingToken);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Event {EventId} skipped after retries", deliveryEvent.EventId);
                }
                consumer.Commit(result);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
        finally { consumer.Close(); }
    }

    private async Task HandleWithRetryAsync(DeliveryEvent deliveryEvent, CancellationToken ct)
    {
        for (var attempt = 1; attempt <= 3; attempt++)
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var handler = scope.ServiceProvider.GetRequiredService<NotificationHandler>();
                await handler.HandleAsync(deliveryEvent, ct);
                return;
            }
            catch (Exception ex) when (attempt < 3)
            {
                logger.LogWarning(ex, "Event {EventId} failed, retry {Attempt}/3",
                    deliveryEvent.EventId, attempt);
                await Task.Delay(TimeSpan.FromSeconds(1), ct);
            }
        }
    }
}
