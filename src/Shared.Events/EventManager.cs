namespace Shared.Events
{
    /// <summary>
    /// Event published when a new user is created
    /// </summary>
    public record UserCreatedEvent(Guid Id, string Name, string Email);

    /// <summary>
    /// Event published when a new order is created
    /// </summary>
    public record OrderCreatedEvent(Guid Id, Guid UserId, string Product, int Quantity, decimal Price);
}
