using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrderService.Data;
using OrderService.Kafka;
using OrderService.Models;
using Shared.Events;

namespace OrderService.Controllers;

[ApiController]
[Route("orders")]
public sealed class OrdersController(OrderDbContext context, IKafkaProducer producer, IValidator<CreateOrderRequest> validator) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<Order>> Create([FromBody] CreateOrderRequest request, CancellationToken cancellationToken)
    {
        var validationResult = await validator.ValidateAsync(request, cancellationToken);

        if (!validationResult.IsValid)
        {
            return BadRequest(validationResult.Errors.First().ErrorMessage);
        }
        
        var order = new Order
        {
            Id = Guid.NewGuid(),
            UserId = request.UserId,
            Product = request.Product,
            Quantity = request.Quantity,
            Price = request.Price
        };

        context.Orders.Add(order);
        await context.SaveChangesAsync(cancellationToken);

            // Publish OrderCreatedEvent to Kafka
        var evt = new OrderCreatedEvent(order.Id, order.UserId, order.Product, order.Quantity, order.Price);
        await producer.ProduceAsync(KafkaConstants.OrderCreatedTopic, key: order.Id.ToString(), value: evt, cancellationToken);

        return Created($"/orders/{order.Id}", order);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<Order>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var order = await context.Orders.FindAsync([id], cancellationToken);

        if (order is null)
            return NotFound();

        return Ok(order);
    }

    [HttpGet("user/{userId}")]
    public async Task<ActionResult<IEnumerable<Order>>> GetAllByUserId(Guid userId, CancellationToken cancellationToken)
    {
        var orders = await context.Orders.AsNoTracking().Where(o => o.UserId == userId).ToListAsync(cancellationToken);

        if (orders.Count == 0)
            return NotFound($"No orders found for user {userId}");

        return Ok(orders);
    }
}
