using Moq;
using Microsoft.Extensions.Logging;
using OrderService.Consumers;
using Shared.Events;

namespace OrderService.Tests.Consumers
{
    public class UserCreatedConsumerTests
    {
        [Fact]
        public async Task HandleUserCreated_ShouldLogMessage_WhenEventIsReceived()
        {
            // Arrange
            var loggerMock = new Mock<ILogger<UserCreatedConsumer>>();
            var consumerConfigMock = new Mock<Confluent.Kafka.ConsumerConfig>();

            var consumer = new UserCreatedConsumer(consumerConfigMock.Object, loggerMock.Object);

            var userEvent = new UserCreatedEvent(Guid.NewGuid(), "Priyabrata Dash", "priyabrata.dash@example.com");

            // Act
            // We manually call the internal "Process" method we intend to write
            await consumer.ProcessUserCreatedAsync(userEvent, CancellationToken.None);

            // Assert
            loggerMock.Verify(
                x => x.Log(
                    LogLevel.Information,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("Priyabrata Dash")),
                    It.IsAny<Exception>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Once);
        }
    }
}
