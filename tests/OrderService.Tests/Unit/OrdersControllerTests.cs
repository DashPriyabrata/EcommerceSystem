using FluentAssertions;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Moq;
using OrderService.Controllers;
using OrderService.Data;
using OrderService.Kafka;
using OrderService.Models;
using Shared.Events;

namespace OrderService.Tests.Unit
{
    public class OrdersControllerTests
    {
        private static OrderDbContext GetOrderDbContext()
        {
            var options = new DbContextOptionsBuilder<OrderDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;
            return new OrderDbContext(options);
        }

        #region Create Order Tests

        [Fact]
        public async Task Create_WithValidRequest_ShouldReturnCreatedWithOrder()
        {
            // Arrange
            var db = GetOrderDbContext();
            var mockProducer = new Mock<IKafkaProducer>();
            var mockValidator = new Mock<IValidator<CreateOrderRequest>>();
            mockValidator.Setup(v => v.ValidateAsync(It.IsAny<CreateOrderRequest>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new FluentValidation.Results.ValidationResult());

            var controller = new OrdersController(db, mockProducer.Object, mockValidator.Object);

            var userId = Guid.NewGuid();
            var request = new CreateOrderRequest(userId, "Laptop", 1, 1000);

            // Act
            var result = await controller.Create(request, CancellationToken.None);

            // Assert
            var createdResult = result.Result.Should().BeOfType<CreatedResult>().Subject;
            createdResult.StatusCode.Should().Be(201);
            createdResult.Value.Should().BeOfType<Order>();

            var order = (Order)createdResult.Value!;
            order.UserId.Should().Be(userId);
            order.Product.Should().Be("Laptop");
            order.Quantity.Should().Be(1);
            order.Price.Should().Be(1000);

            // Verify Kafka producer was called
            mockProducer.Verify(
                p => p.ProduceAsync(
                    It.Is<string>(t => t == "order-created"),
                    It.Is<string>(k => k == order.Id.ToString()),
                    It.IsAny<OrderCreatedEvent>(),
                    It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task Create_WithEmptyUserId_ShouldReturnBadRequest()
        {
            // Arrange
            var db = GetOrderDbContext();
            var mockProducer = new Mock<IKafkaProducer>();
            var mockValidator = new Mock<IValidator<CreateOrderRequest>>();
            var validationFailure = new FluentValidation.Results.ValidationFailure("UserId", "UserId is required.");
            mockValidator.Setup(v => v.ValidateAsync(It.IsAny<CreateOrderRequest>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new FluentValidation.Results.ValidationResult([validationFailure]));

            var controller = new OrdersController(db, mockProducer.Object, mockValidator.Object);

            var request = new CreateOrderRequest(Guid.Empty, "Laptop", 1, 1000);

            // Act
            var result = await controller.Create(request, CancellationToken.None);

            // Assert
            var badRequestResult = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
            badRequestResult.Value.Should().Be("UserId is required.");
        }

        [Fact]
        public async Task Create_WithEmptyProduct_ShouldReturnBadRequest()
        {
            // Arrange
            var db = GetOrderDbContext();
            var mockProducer = new Mock<IKafkaProducer>();
            var mockValidator = new Mock<IValidator<CreateOrderRequest>>();
            var validationFailure = new FluentValidation.Results.ValidationFailure("Product", "Product is required.");
            mockValidator.Setup(v => v.ValidateAsync(It.IsAny<CreateOrderRequest>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new FluentValidation.Results.ValidationResult([validationFailure]));

            var controller = new OrdersController(db, mockProducer.Object, mockValidator.Object);

            var userId = Guid.NewGuid();
            var request = new CreateOrderRequest(userId, "", 1, 1000);

            // Act
            var result = await controller.Create(request, CancellationToken.None);

            // Assert
            var badRequestResult = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
            badRequestResult.Value.Should().Be("Product is required.");
        }

        [Fact]
        public async Task Create_WithZeroQuantity_ShouldReturnBadRequest()
        {
            // Arrange
            var db = GetOrderDbContext();
            var mockProducer = new Mock<IKafkaProducer>();
            var mockValidator = new Mock<IValidator<CreateOrderRequest>>();
            var validationFailure = new FluentValidation.Results.ValidationFailure("Quantity", "Quantity must be greater than zero.");
            mockValidator.Setup(v => v.ValidateAsync(It.IsAny<CreateOrderRequest>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new FluentValidation.Results.ValidationResult([validationFailure]));

            var controller = new OrdersController(db, mockProducer.Object, mockValidator.Object);

            var userId = Guid.NewGuid();
            var request = new CreateOrderRequest(userId, "Laptop", 0, 1000);

            // Act
            var result = await controller.Create(request, CancellationToken.None);

            // Assert
            var badRequestResult = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
            badRequestResult.Value.Should().Be("Quantity must be greater than zero.");
        }

        [Fact]
        public async Task Create_WithNegativeQuantity_ShouldReturnBadRequest()
        {
            // Arrange
            var db = GetOrderDbContext();
            var mockProducer = new Mock<IKafkaProducer>();
            var mockValidator = new Mock<IValidator<CreateOrderRequest>>();
            var validationFailure = new FluentValidation.Results.ValidationFailure("Quantity", "Quantity must be greater than zero.");
            mockValidator.Setup(v => v.ValidateAsync(It.IsAny<CreateOrderRequest>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new FluentValidation.Results.ValidationResult([validationFailure]));

            var controller = new OrdersController(db, mockProducer.Object, mockValidator.Object);

            var userId = Guid.NewGuid();
            var request = new CreateOrderRequest(userId, "Laptop", -5, 1000);

            // Act
            var result = await controller.Create(request, CancellationToken.None);

            // Assert
            var badRequestResult = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
            badRequestResult.Value.Should().Be("Quantity must be greater than zero.");
        }

        [Fact]
        public async Task Create_WithZeroPrice_ShouldReturnBadRequest()
        {
            // Arrange
            var db = GetOrderDbContext();
            var mockProducer = new Mock<IKafkaProducer>();
            var mockValidator = new Mock<IValidator<CreateOrderRequest>>();
            var validationFailure = new FluentValidation.Results.ValidationFailure("Price", "Price must be greater than zero.");
            mockValidator.Setup(v => v.ValidateAsync(It.IsAny<CreateOrderRequest>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new FluentValidation.Results.ValidationResult([validationFailure]));

            var controller = new OrdersController(db, mockProducer.Object, mockValidator.Object);

            var userId = Guid.NewGuid();
            var request = new CreateOrderRequest(userId, "Laptop", 1, 0);

            // Act
            var result = await controller.Create(request, CancellationToken.None);

            // Assert
            var badRequestResult = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
            badRequestResult.Value.Should().Be("Price must be greater than zero.");
        }

        [Fact]
        public async Task Create_WithNegativePrice_ShouldReturnBadRequest()
        {
            // Arrange
            var db = GetOrderDbContext();
            var mockProducer = new Mock<IKafkaProducer>();
            var mockValidator = new Mock<IValidator<CreateOrderRequest>>();
            var validationFailure = new FluentValidation.Results.ValidationFailure("Price", "Price must be greater than zero.");
            mockValidator.Setup(v => v.ValidateAsync(It.IsAny<CreateOrderRequest>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new FluentValidation.Results.ValidationResult(new[] { validationFailure }));

            var controller = new OrdersController(db, mockProducer.Object, mockValidator.Object);

            var userId = Guid.NewGuid();
            var request = new CreateOrderRequest(userId, "Laptop", 1, -50.00m);

            // Act
            var result = await controller.Create(request, CancellationToken.None);

            // Assert
            var badRequestResult = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
            badRequestResult.Value.Should().Be("Price must be greater than zero.");
        }

        [Fact]
        public async Task Create_ShouldPersistOrderToDatabase()
        {
            // Arrange
            var db = GetOrderDbContext();
            var mockProducer = new Mock<IKafkaProducer>();
            var mockValidator = new Mock<IValidator<CreateOrderRequest>>();
            mockValidator.Setup(v => v.ValidateAsync(It.IsAny<CreateOrderRequest>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new FluentValidation.Results.ValidationResult());

            var controller = new OrdersController(db, mockProducer.Object, mockValidator.Object);

            var userId = Guid.NewGuid();
            var request = new CreateOrderRequest(userId, "Laptop", 2, 1000);

            // Act
            await controller.Create(request, CancellationToken.None);

            // Assert
            var savedOrders = await db.Orders.Where(o => o.UserId == userId).ToListAsync();
            savedOrders.Should().HaveCount(1);
            savedOrders[0].Product.Should().Be("Laptop");
            savedOrders[0].Quantity.Should().Be(2);
        }

        #endregion

        #region GetById Tests

        [Fact]
        public async Task GetById_WithExistingOrder_ShouldReturnOkWithOrder()
        {
            // Arrange
            var db = GetOrderDbContext();
            var mockProducer = new Mock<IKafkaProducer>();
            var mockValidator = new Mock<IValidator<CreateOrderRequest>>();
            var controller = new OrdersController(db, mockProducer.Object, mockValidator.Object);

            var userId = Guid.NewGuid();
            var orderId = Guid.NewGuid();
            var order = new Order
            {
                Id = orderId,
                UserId = userId,
                Product = "Monitor",
                Quantity = 1,
                Price = 500
            };
            db.Orders.Add(order);
            await db.SaveChangesAsync();

            // Act
            var result = await controller.GetById(orderId, CancellationToken.None);

            // Assert
            var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
            okResult.StatusCode.Should().Be(200);
            okResult.Value.Should().BeOfType<Order>();

            var returnedOrder = (Order)okResult.Value!;
            returnedOrder.Id.Should().Be(orderId);
            returnedOrder.UserId.Should().Be(userId);
            returnedOrder.Product.Should().Be("Monitor");
        }

        [Fact]
        public async Task GetById_WithNonExistentOrder_ShouldReturnNotFound()
        {
            // Arrange
            var db = GetOrderDbContext();
            var mockProducer = new Mock<IKafkaProducer>();
            var mockValidator = new Mock<IValidator<CreateOrderRequest>>();
            var controller = new OrdersController(db, mockProducer.Object, mockValidator.Object);

            var nonExistentId = Guid.NewGuid();

            // Act
            var result = await controller.GetById(nonExistentId, CancellationToken.None);

            // Assert
            result.Result.Should().BeOfType<NotFoundResult>();
        }

        #endregion

        #region GetAllByUserId Tests

        [Fact]
        public async Task GetAllByUserId_WithExistingOrders_ShouldReturnOkWithOrderList()
        {
            // Arrange
            var db = GetOrderDbContext();
            var mockProducer = new Mock<IKafkaProducer>();
            var mockValidator = new Mock<IValidator<CreateOrderRequest>>();
            var controller = new OrdersController(db, mockProducer.Object, mockValidator.Object);

            var userId = Guid.NewGuid();
            var orders = new[]
            {
            new Order { Id = Guid.NewGuid(), UserId = userId, Product = "Laptop", Quantity = 1, Price = 1000 },
            new Order { Id = Guid.NewGuid(), UserId = userId, Product = "Mouse", Quantity = 2, Price = 29 },
            new Order { Id = Guid.NewGuid(), UserId = userId, Product = "Keyboard", Quantity = 1, Price = 149.99m }
        };
            db.Orders.AddRange(orders);
            await db.SaveChangesAsync();

            // Act
            var result = await controller.GetAllByUserId(userId, CancellationToken.None);

            // Assert
            var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
            okResult.StatusCode.Should().Be(200);
            okResult.Value.Should().BeOfType<List<Order>>();

            var returnedOrders = (List<Order>)okResult.Value!;
            returnedOrders.Should().HaveCount(3);
            returnedOrders.Should().AllSatisfy(o => o.UserId.Should().Be(userId));
        }

        [Fact]
        public async Task GetAllByUserId_WithNoOrders_ShouldReturnNotFound()
        {
            // Arrange
            var db = GetOrderDbContext();
            var mockProducer = new Mock<IKafkaProducer>();
            var mockValidator = new Mock<IValidator<CreateOrderRequest>>();
            var controller = new OrdersController(db, mockProducer.Object, mockValidator.Object);

            var userIdWithNoOrders = Guid.NewGuid();

            // Act
            var result = await controller.GetAllByUserId(userIdWithNoOrders, CancellationToken.None);

            // Assert
            var notFoundResult = result.Result.Should().BeOfType<NotFoundObjectResult>().Subject;
            notFoundResult.Value.Should().Be($"No orders found for user {userIdWithNoOrders}");
        }

        [Fact]
        public async Task GetAllByUserId_WithMultipleUsers_ShouldReturnOnlyUsersOrders()
        {
            // Arrange
            var db = GetOrderDbContext();
            var mockProducer = new Mock<IKafkaProducer>();
            var mockValidator = new Mock<IValidator<CreateOrderRequest>>();
            var controller = new OrdersController(db, mockProducer.Object, mockValidator.Object);

            var user1Id = Guid.NewGuid();
            var user2Id = Guid.NewGuid();

            var orders = new[]
            {
            new Order { Id = Guid.NewGuid(), UserId = user1Id, Product = "Laptop", Quantity = 1, Price = 1000 },
            new Order { Id = Guid.NewGuid(), UserId = user2Id, Product = "Monitor", Quantity = 1, Price = 300 },
            new Order { Id = Guid.NewGuid(), UserId = user1Id, Product = "Mouse", Quantity = 2, Price = 29 }
        };
            db.Orders.AddRange(orders);
            await db.SaveChangesAsync();

            // Act
            var result = await controller.GetAllByUserId(user1Id, CancellationToken.None);

            // Assert
            var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
            var returnedOrders = (List<Order>)okResult.Value!;
            returnedOrders.Should().HaveCount(2);
            returnedOrders.Should().AllSatisfy(o => o.UserId.Should().Be(user1Id));
        }

        #endregion
    }
}
