namespace CodeToClarity.Domain.Orders;

using CodeToClarity.Domain.Common;

public sealed record OrderCreatedDomainEvent(Guid OrderId, Guid CustomerId, decimal TotalAmount) : IDomainEvent
{
    public Guid EventId { get; } = Guid.NewGuid();
    public DateTimeOffset OccurredOnUtc { get; } = DateTimeOffset.UtcNow;
}

public sealed record OrderCreatedIntegrationEvent(Guid EventId, Guid OrderId, Guid CustomerId, decimal TotalAmount);

public class Order : AggregateRoot
{
    public Guid Id { get; private set; }
    public Guid CustomerId { get; private set; }
    public decimal TotalAmount { get; private set; }
    public string Status { get; private set; } = string.Empty;
    public DateTimeOffset CreatedOnUtc { get; private set; }

    private Order() { }

    public static Order Create(Guid customerId, decimal totalAmount)
    {
        var order = new Order
        {
            Id = Guid.NewGuid(),
            CustomerId = customerId,
            TotalAmount = totalAmount,
            Status = "Pending",
            CreatedOnUtc = DateTimeOffset.UtcNow
        };

        order.RaiseDomainEvent(new OrderCreatedDomainEvent(order.Id, customerId, totalAmount));
        return order;
    }
}
