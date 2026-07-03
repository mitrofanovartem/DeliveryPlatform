using System.Text.Json;
using Confluent.Kafka;

namespace DeliveryPlatform.DeliveryService.Events;

public interface IDeliveryEventProducer
{
    Task PublishAsync(DeliveryEvent deliveryEvent, CancellationToken cancellationToken);
}

public sealed class DeliveryEventProducer(
    IProducer<string, string> producer,
    IConfiguration configuration,
    ILogger<DeliveryEventProducer> logger) : IDeliveryEventProducer
{
    public async Task PublishAsync(DeliveryEvent deliveryEvent, CancellationToken ct)
    {
        var topic = configuration["Kafka:Topic"]!;
        var result = await producer.ProduceAsync(topic, new Message<string, string>
        {
            Key = deliveryEvent.DeliveryId.ToString(),
            Value = JsonSerializer.Serialize(deliveryEvent)
        }, ct);
        logger.LogInformation("Delivery event {EventId} sent to {Topic}/{Partition}",
            deliveryEvent.EventId, result.Topic, result.Partition.Value);
    }
}
