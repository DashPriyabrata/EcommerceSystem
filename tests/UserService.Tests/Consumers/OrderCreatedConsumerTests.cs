using Moq;
using Microsoft.Extensions.Logging;
using UserService.Consumers;
using Shared.Events;

namespace UserService.Tests.Consumers
{
    public class OrderCreatedConsumerTests
    {
        [Fact]
        public async Task HandleOrderCreated_ShouldLogMessage_WhenEventIsReceived()
        {
            // Arrange
            var loggerMock = new Mock<ILogger<OrderCreatedConsumer>>();
            var consumer = new OrderCreatedConsumer(loggerMock.Object);

            var orderEvent = new OrderCreatedEvent(Guid.NewGuid(), Guid.NewGuid(), "Laptop", 1, 1000m);

            // Act
            // We manually call the internal "Process" method we intend to write
            await consumer.ProcessOrderCreatedAsync(orderEvent, CancellationToken.None);

            // Assert
            loggerMock.Verify(
                x => x.Log(
                    LogLevel.Information,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("Laptop")),
                    It.IsAny<Exception>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Once);
        }
    }
}