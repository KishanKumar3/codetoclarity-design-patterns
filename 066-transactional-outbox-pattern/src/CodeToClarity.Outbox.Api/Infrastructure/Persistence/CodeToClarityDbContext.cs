namespace CodeToClarity.Infrastructure.Persistence;

using System.Diagnostics;
using System.Text.Json;
using CodeToClarity.Domain.Common;
using CodeToClarity.Domain.Orders;
using Microsoft.EntityFrameworkCore;

public sealed class OutboxMessage
{
    public Guid Id { get; init; }
    public DateTimeOffset OccurredOnUtc { get; init; }
    public string Type { get; init; } = string.Empty;
    public string Payload { get; init; } = string.Empty;
    public DateTimeOffset? ProcessedOnUtc { get; set; }
    public int RetryCount { get; set; }
    public string? Error { get; set; }
    public string? TraceId { get; init; }
}

public sealed class InboxMessage
{
    public Guid Id { get; init; }
    public string ConsumerName { get; init; } = string.Empty;
    public DateTimeOffset ReceivedOnUtc { get; init; }
}

public sealed class BillingInvoice
{
    public Guid Id { get; init; }
    public Guid OrderId { get; init; }
    public decimal Amount { get; init; }
    public DateTimeOffset BilledOnUtc { get; init; }
}

public class CodeToClarityDbContext(DbContextOptions<CodeToClarityDbContext> options) : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<InboxMessage> InboxMessages => Set<InboxMessage>();
    public DbSet<BillingInvoice> BillingInvoices => Set<BillingInvoice>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Order>(builder =>
        {
            builder.ToTable("orders");
            builder.HasKey(o => o.Id);
            builder.Property(o => o.Id).HasColumnName("id");
            builder.Property(o => o.CustomerId).HasColumnName("customer_id");
            builder.Property(o => o.TotalAmount).HasColumnName("total_amount").HasPrecision(18, 2);
            builder.Property(o => o.Status).HasColumnName("status").HasMaxLength(32).IsRequired();
            builder.Property(o => o.CreatedOnUtc).HasColumnName("created_on_utc");
        });

        modelBuilder.Entity<OutboxMessage>(builder =>
        {
            builder.ToTable("outbox_messages");
            builder.HasKey(m => m.Id);
            builder.Property(m => m.Id).HasColumnName("id");
            builder.Property(m => m.OccurredOnUtc).HasColumnName("occurred_on_utc");
            builder.Property(m => m.Type).HasColumnName("type").HasMaxLength(255).IsRequired();
            builder.Property(m => m.Payload).HasColumnName("payload").HasColumnType("jsonb").IsRequired();
            builder.Property(m => m.ProcessedOnUtc).HasColumnName("processed_on_utc");
            builder.Property(m => m.RetryCount).HasColumnName("retry_count");
            builder.Property(m => m.Error).HasColumnName("error");
            builder.Property(m => m.TraceId).HasColumnName("trace_id").HasMaxLength(128);
            builder.HasIndex(m => m.OccurredOnUtc)
                .HasDatabaseName("idx_outbox_unprocessed")
                .HasFilter("processed_on_utc IS NULL");
        });

        modelBuilder.Entity<InboxMessage>(builder =>
        {
            builder.ToTable("inbox_messages");
            builder.HasKey(m => new { m.Id, m.ConsumerName });
            builder.Property(m => m.Id).HasColumnName("id");
            builder.Property(m => m.ConsumerName).HasColumnName("consumer_name").HasMaxLength(200);
            builder.Property(m => m.ReceivedOnUtc).HasColumnName("received_on_utc");
        });

        modelBuilder.Entity<BillingInvoice>(builder =>
        {
            builder.ToTable("billing_invoices");
            builder.HasKey(i => i.Id);
            builder.Property(i => i.Id).HasColumnName("id");
            builder.Property(i => i.OrderId).HasColumnName("order_id");
            builder.Property(i => i.Amount).HasColumnName("amount").HasPrecision(18, 2);
            builder.Property(i => i.BilledOnUtc).HasColumnName("billed_on_utc");
            builder.HasIndex(i => i.OrderId).IsUnique();
        });
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        ConvertDomainEventsToOutboxMessages();
        return await base.SaveChangesAsync(cancellationToken);
    }

    private void ConvertDomainEventsToOutboxMessages()
    {
        var aggregates = ChangeTracker
            .Entries<AggregateRoot>()
            .Where(entry => entry.Entity.DomainEvents.Count != 0)
            .Select(entry => entry.Entity)
            .ToList();

        var domainEvents = aggregates
            .SelectMany(aggregate =>
            {
                var events = aggregate.DomainEvents.ToList();
                aggregate.ClearDomainEvents();
                return events;
            })
            .ToList();

        if (domainEvents.Count == 0)
        {
            return;
        }

        var currentTraceId = Activity.Current?.Id;

        var outboxMessages = domainEvents.Select(domainEvent => new OutboxMessage
        {
            Id = domainEvent.EventId,
            OccurredOnUtc = domainEvent.OccurredOnUtc,
            Type = domainEvent.GetType().FullName ?? domainEvent.GetType().Name,
            Payload = JsonSerializer.Serialize(domainEvent, domainEvent.GetType()),
            TraceId = currentTraceId
        });

        OutboxMessages.AddRange(outboxMessages);
    }
}
