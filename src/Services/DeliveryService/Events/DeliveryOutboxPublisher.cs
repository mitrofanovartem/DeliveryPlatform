using Confluent.Kafka;
using DeliveryPlatform.DeliveryService.Data;
using Microsoft.EntityFrameworkCore;

namespace DeliveryPlatform.DeliveryService.Events;

public sealed class DeliveryOutboxPublisher(
    IServiceScopeFactory scopeFactory,
    IProducer<string, string> producer,
    IConfiguration configuration,
    ILogger<DeliveryOutboxPublisher> logger
) : BackgroundService
{
    private static readonly TimeSpan IdleDelay = TimeSpan.FromSeconds(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var published = await PublishBatchAsync(stoppingToken);

                if (published == 0)
                {
                    await Task.Delay(IdleDelay, stoppingToken);
                }
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogError(exception, "Outbox publisher iteration failed");
                await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
            }
        }
    }

    private async Task<int> PublishBatchAsync(CancellationToken ct)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<DeliveryDbContext>();
        var messages = await db.OutboxMessages
            .Where(message => message.ProcessedAt == null)
            .OrderBy(message => message.OccurredAt)
            .Take(50)
            .ToArrayAsync(ct);

        if (messages.Length == 0)
        {
            return 0;
        }

        var topic = configuration["Kafka:Topic"]
            ?? throw new InvalidOperationException("Kafka:Topic is not configured");

        foreach (var message in messages)
        {
            try
            {
                await producer.ProduceAsync(
                    topic,
                    new Message<string, string>
                    {
                        Key = message.AggregateId.ToString(),
                        Value = message.Payload
                    },
                    ct
                );
                message.ProcessedAt = DateTimeOffset.UtcNow;
                message.LastError = null;
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                message.Attempts++;
                message.LastError = exception.Message[..Math.Min(exception.Message.Length, 1000)];
                logger.LogWarning(
                    exception,
                    "Outbox event {EventId} could not be published (attempt {Attempt})",
                    message.Id,
                    message.Attempts
                );
                break;
            }
        }

        await db.SaveChangesAsync(ct);
        return messages.Count(message => message.ProcessedAt is not null);
    }
}
