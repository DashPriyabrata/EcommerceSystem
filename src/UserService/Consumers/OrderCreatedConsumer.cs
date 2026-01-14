using System.Text.Json;
using Confluent.Kafka;
using Shared.Events;
using Microsoft.EntityFrameworkCore;
using UserService.Data;

namespace UserService.Consumers
{
    public sealed class OrderCreatedConsumer : BackgroundService
    {
        private readonly ConsumerConfig? _consumerConfig;
        private readonly ILogger<OrderCreatedConsumer> _logger;
        private readonly IServiceProvider _serviceProvider;
        private static readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);

        public OrderCreatedConsumer(ILogger<OrderCreatedConsumer> logger)
        {
            _logger = logger;
            _serviceProvider = null!;
        }

        public OrderCreatedConsumer(ConsumerConfig consumerConfig, ILogger<OrderCreatedConsumer> logger, IServiceProvider serviceProvider)
        {
            _consumerConfig = consumerConfig;
            _logger = logger;
            _serviceProvider = serviceProvider;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            if (_consumerConfig is null)
            {
                _logger.LogError("ConsumerConfig is not configured. OrderCreatedConsumer will not start.");
                return;
            }

            using var consumer = new ConsumerBuilder<string, string>(_consumerConfig)
                .SetErrorHandler((_, e) => _logger.LogError("Kafka error: {Reason}", e.Reason))
                .Build();

            consumer.Subscribe(KafkaConstants.OrderCreatedTopic);

            try
            {
                while (!stoppingToken.IsCancellationRequested)
                {
                    try
                    {
                        var cr = consumer.Consume(stoppingToken);

                        if (cr?.Message?.Value is null)
                            continue;

                        OrderCreatedEvent? evt = null;
                        try
                        {
                            evt = JsonSerializer.Deserialize<OrderCreatedEvent>(cr.Message.Value, _jsonOptions);
                        }
                        catch (JsonException je)
                        {
                            _logger.LogWarning(je, "Failed to deserialize order-created message: {Value}", cr.Message.Value);
                        }

                        if (evt is not null)
                        {
                            await ProcessOrderCreatedAsync(evt, stoppingToken);
                        }
                    }
                    catch (ConsumeException ce)
                    {
                        _logger.LogError(ce, "Consume error: {Reason}", ce.Error.Reason);
                    }

                    await Task.Yield();
                }
            }
            catch (OperationCanceledException)
            {
                // normal shutdown
                _logger.LogInformation("OrderCreatedConsumer is shutting down gracefully");
            }
            finally
            {
                consumer.Close();
                _logger.LogInformation("OrderCreatedConsumer closed");
            }
        }

        public async Task ProcessOrderCreatedAsync(OrderCreatedEvent @event, CancellationToken ct)
        {
            _logger.LogInformation("Order created event processed: OrderId={OrderId}, UserId={UserId}, Product={Product}, Quantity={Quantity}, Price={Price}", 
                @event.Id, @event.UserId, @event.Product, @event.Quantity, @event.Price);

            if (_serviceProvider is not null)
            {
                try
                {
                    using var scope = _serviceProvider.CreateScope();
                    var context = scope.ServiceProvider.GetRequiredService<UserDbContext>();

                    var user = await context.Users.FindAsync(new object[] { @event.UserId }, cancellationToken: ct);
                    if (user != null)
                    {
                        user.TotalOrders += 1;
                        await context.SaveChangesAsync(ct);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error processing order created event for UserId {UserId}", @event.UserId);
                }
            }
        }
    }
}
