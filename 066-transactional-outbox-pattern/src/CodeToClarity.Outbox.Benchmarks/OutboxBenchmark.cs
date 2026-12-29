namespace CodeToClarity.Outbox.Benchmarks;

using BenchmarkDotNet.Attributes;
using CodeToClarity.Domain.Orders;
using CodeToClarity.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

[MemoryDiagnoser]
public class OutboxBenchmark
{
    private DbContextOptions<CodeToClarityDbContext> _options = null!;
    private CodeToClarityDbContext _dbContext = null!;

    [GlobalSetup]
    public void Setup()
    {
        var connectionString = Environment.GetEnvironmentVariable("DB_CONNECTION")
            ?? "Host=localhost;Port=5432;Database=codetoclarity_orders;Username=postgres;Password=postgres";

        _options = new DbContextOptionsBuilder<CodeToClarityDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        _dbContext = new CodeToClarityDbContext(_options);
    }

    [GlobalCleanup]
    public void Cleanup() => _dbContext.Dispose();

    [Benchmark(Baseline = true)]
    public async Task DirectEntitySaveWithoutOutbox()
    {
        var order = Order.Create(Guid.NewGuid(), 199.99m);
        order.ClearDomainEvents();
        _dbContext.Orders.Add(order);
        await _dbContext.SaveChangesAsync();
        _dbContext.ChangeTracker.Clear();
    }

    [Benchmark]
    public async Task EntitySaveWithTransactionalOutbox()
    {
        var order = Order.Create(Guid.NewGuid(), 199.99m);
        _dbContext.Orders.Add(order);
        await _dbContext.SaveChangesAsync();
        _dbContext.ChangeTracker.Clear();
    }
}
