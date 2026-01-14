using System.Text.Json;
using Confluent.Kafka;
using Shared.Events;

namespace OrderService.Consumers
{
    public sealed class UserCreatedConsumer : BackgroundService
    {
        private readonly ConsumerConfig? _consumerConfig;
        private readonly ILogger<UserCreatedConsumer> _logger;
        private static readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);

        public UserCreatedConsumer(ConsumerConfig consumerConfig, ILogger<UserCreatedConsumer> logger)
        {
            _consumerConfig = consumerConfig;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using var consumer = new ConsumerBuilder<string, string>(_consumerConfig)
                .SetErrorHandler((_, e) => _logger.LogError("Kafka error: {Reason}", e.Reason))
                .Build();

            consumer.Subscribe(KafkaConstants.UserCreatedTopic);

            try
            {
                while (!stoppingToken.IsCancellationRequested)
                {
                    try
                    {
                        var cr = consumer.Consume(stoppingToken);

                        if (cr?.Message?.Value is null)
                            continue;

                        UserCreatedEvent? evt = null;
                        try
                        {
                            evt = JsonSerializer.Deserialize<UserCreatedEvent>(cr.Message.Value, _jsonOptions);
                        }
                        catch (JsonException je)
                        {
                            _logger.LogWarning(je, "Failed to deserialize user-created message: {Value}", cr.Message.Value);
                        }

                        if (evt is not null)
                        {
                            await ProcessUserCreatedAsync(evt, stoppingToken);
                        }
                    }
                    catch (ConsumeException ce)
                    {
                        _logger.LogError(ce, "Consume error: {Reason}", ce.Error.Reason);
                        await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
                    }

                    await Task.Yield();
                }
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("UserCreatedConsumer is shutting down gracefully");
            }
            finally
            {
                consumer.Close();
            }
        }

        public Task ProcessUserCreatedAsync(UserCreatedEvent @event, CancellationToken ct)
        {
            _logger.LogInformation("User created event processed: UserId={UserId}, Name={Name}", @event.Id, @event.Name);

            return Task.CompletedTask;
        }
    }
}
