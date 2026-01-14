using System.Text.Json;
using Confluent.Kafka;

namespace UserService.Kafka;

public sealed class KafkaProducer(ProducerConfig producerConfig) : IKafkaProducer, IDisposable
{
    private readonly IProducer<string, string> _producer = new ProducerBuilder<string, string>(producerConfig).Build();
    private static readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);

    public async Task ProduceAsync<T>(string topic, string key, T value, CancellationToken cancellationToken = default)
    {
        var json = JsonSerializer.Serialize(value, _jsonOptions);

        cancellationToken.ThrowIfCancellationRequested();

        await _producer.ProduceAsync(topic, new Message<string, string>
        {
            Key = key,
            Value = json
        }).ConfigureAwait(false);
    }

    public void Dispose()
    {
        _producer.Flush(TimeSpan.FromSeconds(5));
        _producer.Dispose();
    }
}
