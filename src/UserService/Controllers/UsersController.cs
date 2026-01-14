using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shared.Events;
using UserService.Data;
using UserService.Kafka;
using UserService.Models;

namespace UserService.Controllers;

[ApiController]
[Route("users")]
public sealed class UsersController(UserDbContext context, IKafkaProducer producer, IValidator<CreateUserRequest> createValidator, IValidator<UpdateUserRequest> updateValidator) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<User>> Create([FromBody] CreateUserRequest request, CancellationToken cancellationToken)
    {
        var validationResult = await createValidator.ValidateAsync(request, cancellationToken);

        if (!validationResult.IsValid)
            return BadRequest(validationResult.Errors.First().ErrorMessage);

        var emailExists = await context.Users.AnyAsync(u => u.Email == request.Email, cancellationToken);
        if (emailExists)
            return Conflict("A user with this email already exists.");

        var user = new User
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            Email = request.Email
        };

        context.Users.Add(user);
        await context.SaveChangesAsync(cancellationToken);

        var evt = new UserCreatedEvent(user.Id, user.Name, user.Email);
        await producer.ProduceAsync(KafkaConstants.UserCreatedTopic, key: user.Id.ToString(), value: evt, cancellationToken);

        return Created($"/users/{user.Id}", user);
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<User>>> GetAll()
    {
        return await context.Users.AsNoTracking().ToListAsync();
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateUser(Guid id, [FromBody] UpdateUserRequest request, CancellationToken cancellationToken)
    {
        var validationResult = await updateValidator.ValidateAsync(request, cancellationToken);

        if (!validationResult.IsValid)
            return BadRequest(validationResult.Errors.First().ErrorMessage);

        var user = await context.Users.FindAsync([id], cancellationToken);
        
        if (user is null)
            return NotFound($"User with id {id} not found.");

        var emailExists = await context.Users
            .AnyAsync(u => u.Email == request.Email && u.Id != id, cancellationToken);
        
        if (emailExists)
            return Conflict("A user with this email already exists.");

        user.Name = request.Name;
        user.Email = request.Email;

        context.Users.Update(user);
        await context.SaveChangesAsync(cancellationToken);

        return Ok(user);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<User>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var user = await context.Users.FindAsync([id], cancellationToken);

        if (user is null)
            return NotFound($"User with id {id} not found.");

        return Ok(user);
    }
}
