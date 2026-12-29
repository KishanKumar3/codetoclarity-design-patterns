using CodeToClarity.Consumers;
using CodeToClarity.Domain.Orders;
using CodeToClarity.Infrastructure.BackgroundWorkers;
using CodeToClarity.Infrastructure.Messaging;
using CodeToClarity.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Database")
    ?? "Host=localhost;Port=5432;Database=codetoclarity_orders;Username=postgres;Password=postgres";

builder.Services.AddDbContext<CodeToClarityDbContext>(options =>
    options.UseNpgsql(connectionString));

builder.Services.AddSingleton<IMessagePublisher, InMemoryMessagePublisher>();
builder.Services.AddScoped<IdempotentOrderCreatedConsumer>();
builder.Services.AddHostedService<OutboxPublisherWorker>();

var app = builder.Build();

app.MapPost("/api/orders", async (
    CreateOrderRequest request,
    CodeToClarityDbContext db,
    CancellationToken ct) =>
{
    var order = Order.Create(request.CustomerId, request.TotalAmount);
    await db.Orders.AddAsync(order, ct);
    await db.SaveChangesAsync(ct);

    return Results.Created($"/api/orders/{order.Id}", new
    {
        order.Id,
        order.Status,
        order.TotalAmount
    });
});

app.MapGet("/api/outbox/pending", async (CodeToClarityDbContext db, CancellationToken ct) =>
{
    var pending = await db.OutboxMessages
        .Where(m => m.ProcessedOnUtc == null)
        .OrderBy(m => m.OccurredOnUtc)
        .Take(50)
        .ToListAsync(ct);

    return Results.Ok(pending);
});

app.Run();

public sealed record CreateOrderRequest(Guid CustomerId, decimal TotalAmount);

public partial class Program;
