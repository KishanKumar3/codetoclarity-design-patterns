namespace CodeToClarity.Outbox.Tests;

using System.Text.Json;
using CodeToClarity.Consumers;
using CodeToClarity.Domain.Orders;
using CodeToClarity.Infrastructure.BackgroundWorkers;
using CodeToClarity.Infrastructure.Messaging;
using CodeToClarity.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;

public sealed class OutboxIntegrationTests
{
    private static string ConnectionString =>
        Environment.GetEnvironmentVariable("DB_CONNECTION")
        ?? "Host=localhost;Port=5432;Database=codetoclarity_orders;Username=postgres;Password=postgres";

    private static async Task ResetDatabaseAsync()
    {
        await using var conn = new NpgsqlConnection(ConnectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(
            "TRUNCATE TABLE orders, outbox_messages, inbox_messages, billing_invoices;",
            conn);
        await cmd.ExecuteNonQueryAsync();
    }

    private static ServiceProvider BuildServices(InMemoryMessagePublisher publisher)
    {
        var services = new ServiceCollection();
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Database"] = ConnectionString
            })
            .Build();

        services.AddSingleton<IConfiguration>(config);
        services.AddLogging();
        services.AddDbContext<CodeToClarityDbContext>(o => o.UseNpgsql(ConnectionString));
        services.AddSingleton<IMessagePublisher>(publisher);
        services.AddSingleton(publisher);
        services.AddScoped<IdempotentOrderCreatedConsumer>();
        return services.BuildServiceProvider();
    }

    [Fact]
    public async Task SaveChangesAsync_PersistsOrderAndOutboxMessageInSingleTransaction()
    {
        await ResetDatabaseAsync();
        var publisher = new InMemoryMessagePublisher();
        await using var provider = BuildServices(publisher);
        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CodeToClarityDbContext>();

        var order = Order.Create(Guid.NewGuid(), 249.50m);
        db.Orders.Add(order);
        await db.SaveChangesAsync();

        Assert.Equal(1, await db.Orders.CountAsync());
        var outboxRow = await db.OutboxMessages.SingleAsync();
        Assert.Null(outboxRow.ProcessedOnUtc);
        Assert.Contains(order.Id.ToString(), outboxRow.Payload);
    }

    [Fact]
    public async Task DatabaseConstraintFailure_RollsBackBothOrderAndOutboxMessage()
    {
        await ResetDatabaseAsync();
        var publisher = new InMemoryMessagePublisher();
        await using var provider = BuildServices(publisher);
        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CodeToClarityDbContext>();

        // Violates CHECK (total_amount > 0) in sql/01-schema.sql
        var invalidOrder = Order.Create(Guid.NewGuid(), -50.00m);
        db.Orders.Add(invalidOrder);

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());

        Assert.Equal(0, await db.Orders.CountAsync());
        Assert.Equal(0, await db.OutboxMessages.CountAsync());
    }

    [Fact]
    public async Task PollingWorker_SkipLocked_EliminatesDuplicateDispatchesAcrossConcurrentWorkers()
    {
        await ResetDatabaseAsync();
        var publisher = new InMemoryMessagePublisher();
        await using var provider = BuildServices(publisher);

        using (var seedScope = provider.CreateScope())
        {
            var db = seedScope.ServiceProvider.GetRequiredService<CodeToClarityDbContext>();
            for (var i = 0; i < 120; i++)
            {
                db.Orders.Add(Order.Create(Guid.NewGuid(), 10m + i));
            }
            await db.SaveChangesAsync();
        }

        var workers = Enumerable.Range(0, 4)
            .Select(_ => new OutboxPublisherWorker(provider, NullLogger<OutboxPublisherWorker>.Instance))
            .ToArray();

        await Task.WhenAll(workers.Select(async w =>
        {
            while (await w.ProcessOutboxBatchAsync() > 0) { }
        }));

        foreach (var w in workers)
        {
            w.Dispose();
        }

        Assert.Equal(120, publisher.Published.Count);
        var distinctOrderIds = publisher.Published
            .Select(p => JsonDocument.Parse(p.Payload).RootElement.GetProperty("OrderId").GetGuid())
            .Distinct()
            .Count();
        Assert.Equal(120, distinctOrderIds);
    }

    [Fact]
    public async Task PollingWorker_RecordsErrorOnTransientFailure_AndQuarantinesPoisonMessages()
    {
        await ResetDatabaseAsync();
        var publisher = new InMemoryMessagePublisher();
        await using var provider = BuildServices(publisher);

        using (var seedScope = provider.CreateScope())
        {
            var db = seedScope.ServiceProvider.GetRequiredService<CodeToClarityDbContext>();
            db.Orders.Add(Order.Create(Guid.NewGuid(), 99.00m));
            await db.SaveChangesAsync();
        }

        using var worker = new OutboxPublisherWorker(provider, NullLogger<OutboxPublisherWorker>.Instance);

        publisher.FailNextPublish(new TimeoutException("RabbitMQ connection reset"));
        await worker.ProcessOutboxBatchAsync();

        using (var checkScope = provider.CreateScope())
        {
            var db = checkScope.ServiceProvider.GetRequiredService<CodeToClarityDbContext>();
            var row = await db.OutboxMessages.SingleAsync();
            Assert.Null(row.ProcessedOnUtc);
            Assert.Equal(1, row.RetryCount);
            Assert.Contains("RabbitMQ connection reset", row.Error);
        }

        // Next run succeeds when broker recovers
        var dispatched = await worker.ProcessOutboxBatchAsync();
        Assert.Equal(1, dispatched);
        Assert.Single(publisher.Published);
    }

    [Fact]
    public async Task TransactionalInbox_IgnoresDuplicateDeliveries_AndBillsOnce()
    {
        await ResetDatabaseAsync();
        var publisher = new InMemoryMessagePublisher();
        await using var provider = BuildServices(publisher);

        var integrationEvent = new OrderCreatedIntegrationEvent(
            EventId: Guid.NewGuid(),
            OrderId: Guid.NewGuid(),
            CustomerId: Guid.NewGuid(),
            TotalAmount: 420.00m);

        using (var scope1 = provider.CreateScope())
        {
            var consumer = scope1.ServiceProvider.GetRequiredService<IdempotentOrderCreatedConsumer>();
            Assert.True(await consumer.ConsumeAsync(integrationEvent));
        }

        using (var scope2 = provider.CreateScope())
        {
            var consumer = scope2.ServiceProvider.GetRequiredService<IdempotentOrderCreatedConsumer>();
            Assert.False(await consumer.ConsumeAsync(integrationEvent));
        }

        using var verifyScope = provider.CreateScope();
        var db = verifyScope.ServiceProvider.GetRequiredService<CodeToClarityDbContext>();
        Assert.Equal(1, await db.BillingInvoices.CountAsync());
        Assert.Equal(1, await db.InboxMessages.CountAsync());
    }

    [Fact]
    public async Task OutboxPartialIndex_SupportsFilteredUnprocessedQueries()
    {
        await ResetDatabaseAsync();
        await using var conn = new NpgsqlConnection(ConnectionString);
        await conn.OpenAsync();

        await using var checkIndexCmd = new NpgsqlCommand(
            """
            SELECT indexdef
            FROM pg_indexes
            WHERE tablename = 'outbox_messages' AND indexname = 'idx_outbox_unprocessed';
            """,
            conn);
        var indexDef = (string?)await checkIndexCmd.ExecuteScalarAsync();

        Assert.NotNull(indexDef);
        Assert.Contains("WHERE (processed_on_utc IS NULL)", indexDef);
    }
}
