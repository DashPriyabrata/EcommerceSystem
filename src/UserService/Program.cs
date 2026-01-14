using Confluent.Kafka;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using UserService.Consumers;
using UserService.Data;
using UserService.Handlers;
using UserService.Kafka;
using UserService.Models;
using UserService.Validators;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();

// EF Core (In-Memory)
builder.Services.AddDbContext<UserDbContext>(options => options.UseInMemoryDatabase("UserDb"));

// Kafka configuration via DI
builder.Services.AddSingleton(sp =>
{
    var config = builder.Configuration.GetSection("Kafka");
    return new ProducerConfig
    {
        BootstrapServers = config["BootstrapServers"] ?? "localhost:9092",
        Acks = Acks.All
    };
});

// Register the Producer
builder.Services.AddSingleton<IProducer<string, string>>(sp =>
{
    var config = sp.GetRequiredService<ProducerConfig>();
    return new ProducerBuilder<string, string>(config).Build();
});

builder.Services.AddSingleton(sp =>
{
    var config = builder.Configuration.GetSection("Kafka");
    return new ConsumerConfig
    {
        BootstrapServers = config["BootstrapServers"] ?? "localhost:9092",
        GroupId = builder.Configuration["Kafka:OrderCreatedConsumerGroupId"] ?? "userservice-order-created-consumer",
        AutoOffsetReset = AutoOffsetReset.Earliest,
        EnableAutoCommit = true
    };
});

builder.Services.AddSingleton<IKafkaProducer, KafkaProducer>();

// Background Kafka consumer - explicitly inject all required dependencies
builder.Services.AddHostedService(sp => 
    new OrderCreatedConsumer(
        sp.GetRequiredService<ConsumerConfig>(),
        sp.GetRequiredService<ILogger<OrderCreatedConsumer>>(),
        sp
    ));

// Add FluentValidation
builder.Services.AddScoped<IValidator<CreateUserRequest>, CreateUserRequestValidator>();
builder.Services.AddScoped<IValidator<UpdateUserRequest>, UpdateUserRequestValidator>();

// Swagger/OpenAPI registration
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Register global exception handler
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();   // Required for standardized error responses

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthorization();

app.MapControllers();

// Ensure the Kafka producer flushes its queue before the app exits
var producer = app.Services.GetRequiredService<IProducer<string, string>>();
app.Lifetime.ApplicationStopping.Register(() => producer.Flush(TimeSpan.FromSeconds(10)));

app.Run();
