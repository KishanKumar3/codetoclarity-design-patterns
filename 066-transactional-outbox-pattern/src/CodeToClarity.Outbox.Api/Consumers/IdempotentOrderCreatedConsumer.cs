namespace CodeToClarity.Consumers;

using CodeToClarity.Domain.Orders;
using CodeToClarity.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

public sealed class IdempotentOrderCreatedConsumer(
    CodeToClarityDbContext dbContext,
    ILogger<IdempotentOrderCreatedConsumer> logger)
{
    public const string ConsumerName = "BillingService.OrderCreatedConsumer";

    public async Task<bool> ConsumeAsync(OrderCreatedIntegrationEvent message, CancellationToken ct = default)
    {
        var alreadyProcessed = await dbContext.InboxMessages
            .AnyAsync(m => m.Id == message.EventId && m.ConsumerName == ConsumerName, ct);

        if (alreadyProcessed)
        {
            logger.LogWarning("Duplicate event {EventId} detected. Skipping.", message.EventId);
            return false;
        }

        dbContext.BillingInvoices.Add(new BillingInvoice
        {
            Id = Guid.NewGuid(),
            OrderId = message.OrderId,
            Amount = message.TotalAmount,
            BilledOnUtc = DateTimeOffset.UtcNow
        });

        dbContext.InboxMessages.Add(new InboxMessage
        {
            Id = message.EventId,
            ConsumerName = ConsumerName,
            ReceivedOnUtc = DateTimeOffset.UtcNow
        });

        await dbContext.SaveChangesAsync(ct);
        return true;
    }
}
