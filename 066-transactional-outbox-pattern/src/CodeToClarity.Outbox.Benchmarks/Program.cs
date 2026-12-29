using System.Collections.Concurrent;
using System.Data;
using System.Diagnostics;
using BenchmarkDotNet.Columns;
using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Diagnosers;
using BenchmarkDotNet.Exporters;
using BenchmarkDotNet.Jobs;
using BenchmarkDotNet.Loggers;
using BenchmarkDotNet.Running;
using BenchmarkDotNet.Validators;
using CodeToClarity.Outbox.Benchmarks;
using Npgsql;

if (args.Contains("--skip-locked-demo"))
{
    await RunConcurrencyBenchmarkAsync();
    return;
}

if (args.Contains("--summary"))
{
    var config = ManualConfig.CreateEmpty()
        .AddJob(Job.ShortRun)
        .AddColumnProvider(DefaultColumnProviders.Instance)
        .AddDiagnoser(MemoryDiagnoser.Default)
        .AddValidator(JitOptimizationsValidator.DontFailOnError)
        .AddLogger(NullLogger.Instance);

    var summary = BenchmarkRunner.Run<OutboxBenchmark>(config);
    ConsoleLogger.Default.WriteLineHeader($"BenchmarkDotNet v0.14.0, {Environment.OSVersion}, .NET {Environment.Version}");
    MarkdownExporter.Console.ExportToLog(summary, ConsoleLogger.Default);
    return;
}

BenchmarkSwitcher.FromAssembly(typeof(OutboxBenchmark).Assembly).Run(args);

static async Task RunConcurrencyBenchmarkAsync()
{
    var connectionString = Environment.GetEnvironmentVariable("DB_CONNECTION")
        ?? "Host=localhost;Port=5432;Database=codetoclarity_orders;Username=postgres;Password=postgres";

    const int workerCount = 20;
    const int rowCount = 1000;
    const int batchSize = 50;

    Console.WriteLine($"CONCURRENCY BENCHMARK: {workerCount} WORKERS POLLING {rowCount:N0} OUTBOX ROWS (BATCH = {batchSize})");
    Console.WriteLine(new string('-', 88));
    Console.WriteLine($"{"Query Strategy",-32} {"Total Time",-14} {"Duplicates",-14} {"Throughput (msg/s)"}");
    Console.WriteLine(new string('-', 88));

    await RunStrategyAsync(connectionString, workerCount, rowCount, batchSize, "Standard SELECT (No Locks)", "");
    await RunStrategyAsync(connectionString, workerCount, rowCount, batchSize, "SELECT FOR UPDATE (Blocking)", "FOR UPDATE");
    await RunStrategyAsync(connectionString, workerCount, rowCount, batchSize, "SELECT FOR UPDATE SKIP LOCKED", "FOR UPDATE SKIP LOCKED");
}

static async Task RunStrategyAsync(
    string connectionString,
    int workerCount,
    int rowCount,
    int batchSize,
    string label,
    string lockClause)
{
    await using (var setupConn = new NpgsqlConnection(connectionString))
    {
        await setupConn.OpenAsync();
        await using var truncate = new NpgsqlCommand("TRUNCATE TABLE outbox_messages;", setupConn);
        await truncate.ExecuteNonQueryAsync();

        await using var writer = await setupConn.BeginBinaryImportAsync(
            "COPY outbox_messages (id, occurred_on_utc, type, payload, retry_count) FROM STDIN (FORMAT BINARY)");
        var baseTime = DateTimeOffset.UtcNow;
        for (var i = 0; i < rowCount; i++)
        {
            await writer.StartRowAsync();
            await writer.WriteAsync(Guid.NewGuid(), NpgsqlTypes.NpgsqlDbType.Uuid);
            await writer.WriteAsync(baseTime.AddMilliseconds(i), NpgsqlTypes.NpgsqlDbType.TimestampTz);
            await writer.WriteAsync("OrderCreatedDomainEvent", NpgsqlTypes.NpgsqlDbType.Varchar);
            await writer.WriteAsync("{\"orderId\":\"" + Guid.NewGuid() + "\"}", NpgsqlTypes.NpgsqlDbType.Jsonb);
            await writer.WriteAsync(0, NpgsqlTypes.NpgsqlDbType.Integer);
        }
        await writer.CompleteAsync();
    }

    var claimedIds = new ConcurrentBag<Guid>();
    var sw = Stopwatch.StartNew();

    var workers = Enumerable.Range(0, workerCount).Select(async _ =>
    {
        await using var conn = new NpgsqlConnection(connectionString);
        await conn.OpenAsync();

        while (true)
        {
            await using var tx = await conn.BeginTransactionAsync(IsolationLevel.ReadCommitted);
            var sql = $"""
                SELECT id
                FROM outbox_messages
                WHERE processed_on_utc IS NULL
                ORDER BY occurred_on_utc ASC
                LIMIT {batchSize}
                {lockClause};
                """;

            var batch = new List<Guid>(batchSize);
            await using (var cmd = new NpgsqlCommand(sql, conn, tx))
            await using (var reader = await cmd.ExecuteReaderAsync())
            {
                while (await reader.ReadAsync())
                {
                    batch.Add(reader.GetGuid(0));
                }
            }

            if (batch.Count == 0)
            {
                await tx.CommitAsync();
                break;
            }

            // Simulate 4ms broker network publish inside the active transaction
            await Task.Delay(4);

            foreach (var id in batch)
            {
                claimedIds.Add(id);
            }

            await using (var upd = new NpgsqlCommand(
                "UPDATE outbox_messages SET processed_on_utc = NOW() WHERE id = ANY(@Ids);", conn, tx))
            {
                upd.Parameters.AddWithValue("Ids", batch.ToArray());
                await upd.ExecuteNonQueryAsync();
            }

            await tx.CommitAsync();
        }
    });

    await Task.WhenAll(workers);
    sw.Stop();

    var totalClaimed = claimedIds.Count;
    var uniqueClaimed = claimedIds.Distinct().Count();
    var duplicates = totalClaimed - uniqueClaimed;
    var throughput = uniqueClaimed / Math.Max(0.001, sw.Elapsed.TotalSeconds);

    Console.WriteLine($"{label,-32} {sw.ElapsedMilliseconds,6} ms      {duplicates,6}         {throughput,9:N0} msg/s");
}
