using System.Text;
using System.Text.Json;
using Confluent.Kafka;
using DeliveryPlatform.Contracts.DeliveryEvents;

namespace DeliveryPlatform.NotificationService.Notifications;

public sealed class DeliveryEventConsumer(
    IConfiguration configuration,
    IServiceScopeFactory scopeFactory,
    IProducer<string, string> producer,
    ILogger<DeliveryEventConsumer> logger
) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var config = new ConsumerConfig
        {
            BootstrapServers = configuration["Kafka:BootstrapServers"],
            GroupId = configuration["Kafka:GroupId"],
            AutoOffsetReset = AutoOffsetReset.Earliest,
            EnableAutoCommit = false,
            EnableAutoOffsetStore = false
        };

        using var consumer = new ConsumerBuilder<string, string>(config).Build();
        consumer.Subscribe(
            configuration["Kafka:Topic"]
            ?? throw new InvalidOperationException("Kafka:Topic is not configured")
        );

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                ConsumeResult<string, string> result;

                try
                {
                    result = consumer.Consume(stoppingToken);
                }
                catch (ConsumeException exception)
                {
                    logger.LogError(exception, "Kafka consume failed");
                    await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
                    continue;
                }

                var handled = await HandleRecordAsync(result, stoppingToken);

                if (!handled)
                {
                    consumer.Seek(result.TopicPartitionOffset);
                    await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
                    continue;
                }

                try
                {
                    consumer.Commit(result);
                }
                catch (KafkaException exception)
                {
                    logger.LogWarning(
                        exception,
                        "Could not commit {TopicPartitionOffset}; record will be retried",
                        result.TopicPartitionOffset
                    );
                    consumer.Seek(result.TopicPartitionOffset);
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
        finally
        {
            consumer.Close();
        }
    }

    private async Task<bool> HandleRecordAsync(
        ConsumeResult<string, string> result,
        CancellationToken ct
    )
    {
        try
        {
            var deliveryEvent = JsonSerializer.Deserialize<DeliveryEventV1>(
                result.Message.Value
            ) ?? throw new InvalidOperationException("Kafka event is empty");
            Validate(deliveryEvent);
            await HandleWithRetryAsync(deliveryEvent, ct);
            return true;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(
                exception,
                "Record {TopicPartitionOffset} failed and will be sent to DLT",
                result.TopicPartitionOffset
            );
            return await TryPublishToDltAsync(result, exception, ct);
        }
    }

    private async Task HandleWithRetryAsync(DeliveryEventV1 deliveryEvent, CancellationToken ct)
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
            catch (Exception exception) when (
                exception is not OperationCanceledException
                && attempt < 3
            )
            {
                logger.LogWarning(
                    exception,
                    "Event {EventId} failed, retry {Attempt}/3",
                    deliveryEvent.EventId,
                    attempt
                );
                await Task.Delay(TimeSpan.FromSeconds(attempt), ct);
            }
        }
    }

    private async Task<bool> TryPublishToDltAsync(
        ConsumeResult<string, string> result,
        Exception exception,
        CancellationToken ct
    )
    {
        try
        {
            var dltTopic = configuration["Kafka:DltTopic"]
                ?? throw new InvalidOperationException("Kafka:DltTopic is not configured");
            var headers = new Headers
            {
                { "source-topic", Encoding.UTF8.GetBytes(result.Topic) },
                { "source-partition", BitConverter.GetBytes(result.Partition.Value) },
                { "source-offset", BitConverter.GetBytes(result.Offset.Value) },
                {
                    "error",
                    Encoding.UTF8.GetBytes(
                        exception.Message[..Math.Min(exception.Message.Length, 1000)]
                    )
                }
            };

            await producer.ProduceAsync(
                dltTopic,
                new Message<string, string>
                {
                    Key = result.Message.Key,
                    Value = result.Message.Value,
                    Headers = headers
                },
                ct
            );
            return true;
        }
        catch (Exception dltException) when (dltException is not OperationCanceledException)
        {
            logger.LogError(
                dltException,
                "Could not publish {TopicPartitionOffset} to DLT",
                result.TopicPartitionOffset
            );
            return false;
        }
    }

    private static void Validate(DeliveryEventV1 deliveryEvent)
    {
        if (deliveryEvent.SchemaVersion != DeliveryEventV1.CurrentSchemaVersion)
        {
            throw new InvalidOperationException(
                $"Unsupported delivery event schema {deliveryEvent.SchemaVersion}"
            );
        }

        if (
            deliveryEvent.EventId == Guid.Empty
            || deliveryEvent.DeliveryId == Guid.Empty
            || string.IsNullOrWhiteSpace(deliveryEvent.EventType)
        )
        {
            throw new InvalidOperationException("Delivery event is invalid");
        }
    }
}
