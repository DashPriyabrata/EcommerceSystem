using Confluent.Kafka;
using System.Text.Json;

namespace OrderService.Kafka;

public sealed class KafkaProducer(ProducerConfig producerConfig, ILogger<KafkaProducer> logger) : IKafkaProducer, IDisposable
{
    private readonly IProducer<string, string> _producer = new ProducerBuilder<string, string>(producerConfig).Build();
    // Define the options (ideally as a static/readonly member to avoid allocation)
    private static readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);

    public async Task ProduceAsync<T>(string topic, string key, T value, CancellationToken cancellationToken = default)
    {
        
        var json = JsonSerializer.Serialize(value, _jsonOptions);

        // Confluent's ProduceAsync doesn't accept CancellationToken; honor it explicitly.
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            await _producer.ProduceAsync(topic, new Message<string, string>
            {
                Key = key,
                Value = json
            }).ConfigureAwait(false);
        }

        catch (ProduceException<string, string> ex)
        {
            logger.LogError(ex, "Kafka delivery failed for topic {Topic} with key {Key}. Error: {Reason}",
                topic, key, ex.Error.Reason);
            throw; // Re-throw to let the Global Exception Handler handle the API response
        }
    }

    public void Dispose()
    {
        _producer.Flush(TimeSpan.FromSeconds(5));
        _producer.Dispose();
    }
}
