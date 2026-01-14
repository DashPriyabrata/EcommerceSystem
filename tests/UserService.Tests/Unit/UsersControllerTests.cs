using FluentAssertions;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Moq;
using UserService.Controllers;
using UserService.Data;
using UserService.Kafka;
using UserService.Models;
using Shared.Events;

namespace UserService.Tests.Unit
{
    public class UsersControllerTests
    {
        private static UserDbContext GetUserDbContext()
        {
            var options = new DbContextOptionsBuilder<UserDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;
            return new UserDbContext(options);
        }

        #region Create User Tests

        [Fact]
        public async Task Create_WithValidRequest_ShouldReturnCreatedWithUser()
        {
            // Arrange
            var db = GetUserDbContext();
            var mockProducer = new Mock<IKafkaProducer>();
            var mockCreateValidator = new Mock<IValidator<CreateUserRequest>>();
            var mockUpdateValidator = new Mock<IValidator<UpdateUserRequest>>();

            mockCreateValidator.Setup(v => v.ValidateAsync(It.IsAny<CreateUserRequest>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new FluentValidation.Results.ValidationResult());

            var controller = new UsersController(db, mockProducer.Object, mockCreateValidator.Object, mockUpdateValidator.Object);

            var request = new CreateUserRequest("Priyabrata Dash", "priyabrata.dash@example.com");

            // Act
            var result = await controller.Create(request, CancellationToken.None);

            // Assert
            var createdResult = result.Result.Should().BeOfType<CreatedResult>().Subject;
            createdResult.StatusCode.Should().Be(201);
            createdResult.Value.Should().BeOfType<User>();

            var user = (User)createdResult.Value!;
            user.Name.Should().Be("Priyabrata Dash");
            user.Email.Should().Be("priyabrata.dash@example.com");

            // Verify Kafka producer was called
            mockProducer.Verify(
                p => p.ProduceAsync(
                    It.Is<string>(t => t == "user-created"),
                    It.Is<string>(k => k == user.Id.ToString()),
                    It.IsAny<UserCreatedEvent>(),
                    It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task Create_WithEmptyName_ShouldReturnBadRequest()
        {
            // Arrange
            var db = GetUserDbContext();
            var mockProducer = new Mock<IKafkaProducer>();
            var mockCreateValidator = new Mock<IValidator<CreateUserRequest>>();
            var mockUpdateValidator = new Mock<IValidator<UpdateUserRequest>>();

            var validationFailure = new FluentValidation.Results.ValidationFailure("Name", "Name is required.");
            mockCreateValidator.Setup(v => v.ValidateAsync(It.IsAny<CreateUserRequest>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new FluentValidation.Results.ValidationResult(new[] { validationFailure }));

            var controller = new UsersController(db, mockProducer.Object, mockCreateValidator.Object, mockUpdateValidator.Object);

            var request = new CreateUserRequest("", "priyabrata.dash@example.com");

            // Act
            var result = await controller.Create(request, CancellationToken.None);

            // Assert
            var badRequestResult = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
            badRequestResult.Value.Should().Be("Name is required.");
        }

        [Fact]
        public async Task Create_WithEmptyEmail_ShouldReturnBadRequest()
        {
            // Arrange
            var db = GetUserDbContext();
            var mockProducer = new Mock<IKafkaProducer>();
            var mockCreateValidator = new Mock<IValidator<CreateUserRequest>>();
            var mockUpdateValidator = new Mock<IValidator<UpdateUserRequest>>();

            var validationFailure = new FluentValidation.Results.ValidationFailure("Email", "Email is required.");
            mockCreateValidator.Setup(v => v.ValidateAsync(It.IsAny<CreateUserRequest>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new FluentValidation.Results.ValidationResult(new[] { validationFailure }));

            var controller = new UsersController(db, mockProducer.Object, mockCreateValidator.Object, mockUpdateValidator.Object);

            var request = new CreateUserRequest("Priyabrata Dash", "");

            // Act
            var result = await controller.Create(request, CancellationToken.None);

            // Assert
            var badRequestResult = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
            badRequestResult.Value.Should().Be("Email is required.");
        }

        [Fact]
        public async Task Create_WithInvalidEmail_ShouldReturnBadRequest()
        {
            // Arrange
            var db = GetUserDbContext();
            var mockProducer = new Mock<IKafkaProducer>();
            var mockCreateValidator = new Mock<IValidator<CreateUserRequest>>();
            var mockUpdateValidator = new Mock<IValidator<UpdateUserRequest>>();

            var validationFailure = new FluentValidation.Results.ValidationFailure("Email", "Email must be a valid email address.");
            mockCreateValidator.Setup(v => v.ValidateAsync(It.IsAny<CreateUserRequest>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new FluentValidation.Results.ValidationResult(new[] { validationFailure }));

            var controller = new UsersController(db, mockProducer.Object, mockCreateValidator.Object, mockUpdateValidator.Object);

            var request = new CreateUserRequest("priyabrata.dash@example.com", "invalid-email");

            // Act
            var result = await controller.Create(request, CancellationToken.None);

            // Assert
            var badRequestResult = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
            badRequestResult.Value.Should().Be("Email must be a valid email address.");
        }

        [Fact]
        public async Task Create_WithDuplicateEmail_ShouldReturnConflict()
        {
            // Arrange
            var db = GetUserDbContext();
            var mockProducer = new Mock<IKafkaProducer>();
            var mockCreateValidator = new Mock<IValidator<CreateUserRequest>>();
            var mockUpdateValidator = new Mock<IValidator<UpdateUserRequest>>();

            mockCreateValidator.Setup(v => v.ValidateAsync(It.IsAny<CreateUserRequest>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new FluentValidation.Results.ValidationResult());

            var controller = new UsersController(db, mockProducer.Object, mockCreateValidator.Object, mockUpdateValidator.Object);

            // Add existing user with same email
            var existingUser = new User
            {
                Id = Guid.NewGuid(),
                Name = "Existing User",
                Email = "priyabrata.dash@example.com"
            };
            db.Users.Add(existingUser);
            await db.SaveChangesAsync();

            var request = new CreateUserRequest("Priyabrata Dash", "priyabrata.dash@example.com");

            // Act
            var result = await controller.Create(request, CancellationToken.None);

            // Assert
            var conflictResult = result.Result.Should().BeOfType<ConflictObjectResult>().Subject;
            conflictResult.Value.Should().Be("A user with this email already exists.");
        }

        [Fact]
        public async Task Create_ShouldPersistUserToDatabase()
        {
            // Arrange
            var db = GetUserDbContext();
            var mockProducer = new Mock<IKafkaProducer>();
            var mockCreateValidator = new Mock<IValidator<CreateUserRequest>>();
            var mockUpdateValidator = new Mock<IValidator<UpdateUserRequest>>();

            mockCreateValidator.Setup(v => v.ValidateAsync(It.IsAny<CreateUserRequest>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new FluentValidation.Results.ValidationResult());

            var controller = new UsersController(db, mockProducer.Object, mockCreateValidator.Object, mockUpdateValidator.Object);

            var request = new CreateUserRequest("Priyabrata Dash", "priyabrata.dash@example.com");

            // Act
            await controller.Create(request, CancellationToken.None);

            // Assert
            var savedUsers = await db.Users.Where(u => u.Email == "priyabrata.dash@example.com").ToListAsync();
            savedUsers.Should().HaveCount(1);
            savedUsers[0].Name.Should().Be("Priyabrata Dash");
        }

        #endregion

        #region GetById Tests

        [Fact]
        public async Task GetById_WithExistingUser_ShouldReturnOkWithUser()
        {
            // Arrange
            var db = GetUserDbContext();
            var mockProducer = new Mock<IKafkaProducer>();
            var mockCreateValidator = new Mock<IValidator<CreateUserRequest>>();
            var mockUpdateValidator = new Mock<IValidator<UpdateUserRequest>>();

            var controller = new UsersController(db, mockProducer.Object, mockCreateValidator.Object, mockUpdateValidator.Object);

            var userId = Guid.NewGuid();
            var user = new User
            {
                Id = userId,
                Name = "Priyabrata Dash",
                Email = "priyabrata.dash@example.com"
            };
            db.Users.Add(user);
            await db.SaveChangesAsync();

            // Act
            var result = await controller.GetById(userId, CancellationToken.None);

            // Assert
            var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
            okResult.StatusCode.Should().Be(200);
            okResult.Value.Should().BeOfType<User>();

            var returnedUser = (User)okResult.Value!;
            returnedUser.Id.Should().Be(userId);
            returnedUser.Name.Should().Be("Priyabrata Dash");
            returnedUser.Email.Should().Be("priyabrata.dash@example.com");
        }

        [Fact]
        public async Task GetById_WithNonExistentUser_ShouldReturnNotFound()
        {
            // Arrange
            var db = GetUserDbContext();
            var mockProducer = new Mock<IKafkaProducer>();
            var mockCreateValidator = new Mock<IValidator<CreateUserRequest>>();
            var mockUpdateValidator = new Mock<IValidator<UpdateUserRequest>>();

            var controller = new UsersController(db, mockProducer.Object, mockCreateValidator.Object, mockUpdateValidator.Object);

            var nonExistentId = Guid.NewGuid();

            // Act
            var result = await controller.GetById(nonExistentId, CancellationToken.None);

            // Assert
            var notFoundResult = result.Result.Should().BeOfType<NotFoundObjectResult>().Subject;
            notFoundResult.Value.Should().Be($"User with id {nonExistentId} not found.");
        }

        #endregion

        #region GetAll Tests

        [Fact]
        public async Task GetAll_WithMultipleUsers_ShouldReturnAllUsers()
        {
            // Arrange
            var db = GetUserDbContext();
            var mockProducer = new Mock<IKafkaProducer>();
            var mockCreateValidator = new Mock<IValidator<CreateUserRequest>>();
            var mockUpdateValidator = new Mock<IValidator<UpdateUserRequest>>();

            var controller = new UsersController(db, mockProducer.Object, mockCreateValidator.Object, mockUpdateValidator.Object);

            var users = new[]
            {
            new User { Id = Guid.NewGuid(), Name = "Priyabrata Dash", Email = "priyabrata.dash@example.com" },
            new User { Id = Guid.NewGuid(), Name = "Jane Smith", Email = "jane@example.com" },
            new User { Id = Guid.NewGuid(), Name = "Bob Johnson", Email = "bob@example.com" }
        };
            db.Users.AddRange(users);
            await db.SaveChangesAsync();

            // Act
            var result = await controller.GetAll();

            // Assert
            result.Should().BeOfType<ActionResult<IEnumerable<User>>>();
            var returnedUsers = result.Value!.ToList();
            returnedUsers.Should().HaveCount(3);
        }

        [Fact]
        public async Task GetAll_WithNoUsers_ShouldReturnEmptyList()
        {
            // Arrange
            var db = GetUserDbContext();
            var mockProducer = new Mock<IKafkaProducer>();
            var mockCreateValidator = new Mock<IValidator<CreateUserRequest>>();
            var mockUpdateValidator = new Mock<IValidator<UpdateUserRequest>>();

            var controller = new UsersController(db, mockProducer.Object, mockCreateValidator.Object, mockUpdateValidator.Object);

            // Act
            var result = await controller.GetAll();

            // Assert
            result.Should().BeOfType<ActionResult<IEnumerable<User>>>();
            var returnedUsers = result.Value!.ToList();
            returnedUsers.Should().HaveCount(0);
        }

        #endregion

        #region UpdateUser Tests

        [Fact]
        public async Task UpdateUser_WithValidRequest_ShouldUpdateAndReturnOk()
        {
            // Arrange
            var db = GetUserDbContext();
            var mockProducer = new Mock<IKafkaProducer>();
            var mockCreateValidator = new Mock<IValidator<CreateUserRequest>>();
            var mockUpdateValidator = new Mock<IValidator<UpdateUserRequest>>();

            mockUpdateValidator.Setup(v => v.ValidateAsync(It.IsAny<UpdateUserRequest>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new FluentValidation.Results.ValidationResult());

            var controller = new UsersController(db, mockProducer.Object, mockCreateValidator.Object, mockUpdateValidator.Object);

            var userId = Guid.NewGuid();
            var user = new User
            {
                Id = userId,
                Name = "Priyabrata Dash",
                Email = "priyabrata.dash@example.com"
            };
            db.Users.Add(user);
            await db.SaveChangesAsync();

            var updateRequest = new UpdateUserRequest("Dash Priyabrata", "pdash@example.com");

            // Act
            var result = await controller.UpdateUser(userId, updateRequest, CancellationToken.None);

            // Assert
            var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
            okResult.StatusCode.Should().Be(200);
            okResult.Value.Should().BeOfType<User>();

            var updatedUser = (User)okResult.Value!;
            updatedUser.Id.Should().Be(userId);
            updatedUser.Name.Should().Be("Dash Priyabrata");
            updatedUser.Email.Should().Be("pdash@example.com");
        }

        [Fact]
        public async Task UpdateUser_WithEmptyName_ShouldReturnBadRequest()
        {
            // Arrange
            var db = GetUserDbContext();
            var mockProducer = new Mock<IKafkaProducer>();
            var mockCreateValidator = new Mock<IValidator<CreateUserRequest>>();
            var mockUpdateValidator = new Mock<IValidator<UpdateUserRequest>>();

            var validationFailure = new FluentValidation.Results.ValidationFailure("Name", "Name is required.");
            mockUpdateValidator.Setup(v => v.ValidateAsync(It.IsAny<UpdateUserRequest>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new FluentValidation.Results.ValidationResult(new[] { validationFailure }));

            var controller = new UsersController(db, mockProducer.Object, mockCreateValidator.Object, mockUpdateValidator.Object);

            var userId = Guid.NewGuid();
            var user = new User { Id = userId, Name = "Priyabrata Dash", Email = "priyabrata.dash@example.com" };
            db.Users.Add(user);
            await db.SaveChangesAsync();

            var updateRequest = new UpdateUserRequest("", "priyabrata.dash@example.com");

            // Act
            var result = await controller.UpdateUser(userId, updateRequest, CancellationToken.None);

            // Assert
            var badRequestResult = result.Should().BeOfType<BadRequestObjectResult>().Subject;
            badRequestResult.Value.Should().Be("Name is required.");
        }

        [Fact]
        public async Task UpdateUser_WithEmptyEmail_ShouldReturnBadRequest()
        {
            // Arrange
            var db = GetUserDbContext();
            var mockProducer = new Mock<IKafkaProducer>();
            var mockCreateValidator = new Mock<IValidator<CreateUserRequest>>();
            var mockUpdateValidator = new Mock<IValidator<UpdateUserRequest>>();

            var validationFailure = new FluentValidation.Results.ValidationFailure("Email", "Email is required.");
            mockUpdateValidator.Setup(v => v.ValidateAsync(It.IsAny<UpdateUserRequest>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new FluentValidation.Results.ValidationResult(new[] { validationFailure }));

            var controller = new UsersController(db, mockProducer.Object, mockCreateValidator.Object, mockUpdateValidator.Object);

            var userId = Guid.NewGuid();
            var user = new User { Id = userId, Name = "Priyabrata Dash", Email = "priyabrata.dash@example.com" };
            db.Users.Add(user);
            await db.SaveChangesAsync();

            var updateRequest = new UpdateUserRequest("Priyabrata Dash", "");

            // Act
            var result = await controller.UpdateUser(userId, updateRequest, CancellationToken.None);

            // Assert
            var badRequestResult = result.Should().BeOfType<BadRequestObjectResult>().Subject;
            badRequestResult.Value.Should().Be("Email is required.");
        }

        [Fact]
        public async Task UpdateUser_WithInvalidEmail_ShouldReturnBadRequest()
        {
            // Arrange
            var db = GetUserDbContext();
            var mockProducer = new Mock<IKafkaProducer>();
            var mockCreateValidator = new Mock<IValidator<CreateUserRequest>>();
            var mockUpdateValidator = new Mock<IValidator<UpdateUserRequest>>();

            var validationFailure = new FluentValidation.Results.ValidationFailure("Email", "Email must be a valid email address.");
            mockUpdateValidator.Setup(v => v.ValidateAsync(It.IsAny<UpdateUserRequest>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new FluentValidation.Results.ValidationResult(new[] { validationFailure }));

            var controller = new UsersController(db, mockProducer.Object, mockCreateValidator.Object, mockUpdateValidator.Object);

            var userId = Guid.NewGuid();
            var user = new User { Id = userId, Name = "Priyabrata Dash", Email = "priyabrata.dash@example.com" };
            db.Users.Add(user);
            await db.SaveChangesAsync();

            var updateRequest = new UpdateUserRequest("Priyabrata Dash", "invalid-email");

            // Act
            var result = await controller.UpdateUser(userId, updateRequest, CancellationToken.None);

            // Assert
            var badRequestResult = result.Should().BeOfType<BadRequestObjectResult>().Subject;
            badRequestResult.Value.Should().Be("Email must be a valid email address.");
        }

        [Fact]
        public async Task UpdateUser_WithNonExistentUser_ShouldReturnNotFound()
        {
            // Arrange
            var db = GetUserDbContext();
            var mockProducer = new Mock<IKafkaProducer>();
            var mockCreateValidator = new Mock<IValidator<CreateUserRequest>>();
            var mockUpdateValidator = new Mock<IValidator<UpdateUserRequest>>();

            mockUpdateValidator.Setup(v => v.ValidateAsync(It.IsAny<UpdateUserRequest>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new FluentValidation.Results.ValidationResult());

            var controller = new UsersController(db, mockProducer.Object, mockCreateValidator.Object, mockUpdateValidator.Object);

            var nonExistentId = Guid.NewGuid();
            var updateRequest = new UpdateUserRequest("Priyabrata Dash", "priyabrata.dash@example.com");

            // Act
            var result = await controller.UpdateUser(nonExistentId, updateRequest, CancellationToken.None);

            // Assert
            var notFoundResult = result.Should().BeOfType<NotFoundObjectResult>().Subject;
            notFoundResult.Value.Should().Be($"User with id {nonExistentId} not found.");
        }

        [Fact]
        public async Task UpdateUser_WithDuplicateEmail_ShouldReturnConflict()
        {
            // Arrange
            var db = GetUserDbContext();
            var mockProducer = new Mock<IKafkaProducer>();
            var mockCreateValidator = new Mock<IValidator<CreateUserRequest>>();
            var mockUpdateValidator = new Mock<IValidator<UpdateUserRequest>>();

            mockUpdateValidator.Setup(v => v.ValidateAsync(It.IsAny<UpdateUserRequest>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new FluentValidation.Results.ValidationResult());

            var controller = new UsersController(db, mockProducer.Object, mockCreateValidator.Object, mockUpdateValidator.Object);

            // Add two users
            var user1Id = Guid.NewGuid();
            var user2Id = Guid.NewGuid();
            var user1 = new User { Id = user1Id, Name = "John Doe", Email = "john@example.com" };
            var user2 = new User { Id = user2Id, Name = "Priyabrata Dash", Email = "priyabrata.dash@example.com" };
            db.Users.AddRange(user1, user2);
            await db.SaveChangesAsync();

            // Try to update user1 with user2's email
            var updateRequest = new UpdateUserRequest("John Doe", "priyabrata.dash@example.com");

            // Act
            var result = await controller.UpdateUser(user1Id, updateRequest, CancellationToken.None);

            // Assert
            var conflictResult = result.Should().BeOfType<ConflictObjectResult>().Subject;
            conflictResult.Value.Should().Be("A user with this email already exists.");
        }

        [Fact]
        public async Task UpdateUser_WithSameEmail_ShouldSucceed()
        {
            // Arrange
            var db = GetUserDbContext();
            var mockProducer = new Mock<IKafkaProducer>();
            var mockCreateValidator = new Mock<IValidator<CreateUserRequest>>();
            var mockUpdateValidator = new Mock<IValidator<UpdateUserRequest>>();

            mockUpdateValidator.Setup(v => v.ValidateAsync(It.IsAny<UpdateUserRequest>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new FluentValidation.Results.ValidationResult());

            var controller = new UsersController(db, mockProducer.Object, mockCreateValidator.Object, mockUpdateValidator.Object);

            var userId = Guid.NewGuid();
            var user = new User { Id = userId, Name = "Priyabrata Dash", Email = "priyabrata.dash@example.com" };
            db.Users.Add(user);
            await db.SaveChangesAsync();

            // Update user with same email but different name
            var updateRequest = new UpdateUserRequest("Priyabrata D.", "priyabrata.dash@example.com");

            // Act
            var result = await controller.UpdateUser(userId, updateRequest, CancellationToken.None);

            // Assert
            var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
            var updatedUser = (User)okResult.Value!;
            updatedUser.Name.Should().Be("Priyabrata D.");
            updatedUser.Email.Should().Be("priyabrata.dash@example.com");
        }

        [Fact]
        public async Task UpdateUser_ShouldPersistChangesToDatabase()
        {
            // Arrange
            var db = GetUserDbContext();
            var mockProducer = new Mock<IKafkaProducer>();
            var mockCreateValidator = new Mock<IValidator<CreateUserRequest>>();
            var mockUpdateValidator = new Mock<IValidator<UpdateUserRequest>>();

            mockUpdateValidator.Setup(v => v.ValidateAsync(It.IsAny<UpdateUserRequest>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new FluentValidation.Results.ValidationResult());

            var controller = new UsersController(db, mockProducer.Object, mockCreateValidator.Object, mockUpdateValidator.Object);

            var userId = Guid.NewGuid();
            var user = new User { Id = userId, Name = "Priyabrata Dash", Email = "priyabrata.dash@example.com" };
            db.Users.Add(user);
            await db.SaveChangesAsync();

            var updateRequest = new UpdateUserRequest("Priyabrata", "priyabrata@example.com");

            // Act
            await controller.UpdateUser(userId, updateRequest, CancellationToken.None);

            // Assert
            var updatedUser = await db.Users.FindAsync(userId);
            updatedUser!.Name.Should().Be("Priyabrata");
            updatedUser.Email.Should().Be("priyabrata@example.com");
        }

        #endregion
    }
}
