namespace CodeToClarity.Infrastructure.BackgroundWorkers;

using System.Data;
using CodeToClarity.Infrastructure.Messaging;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Npgsql;

public sealed class OutboxPublisherWorker(
    IServiceProvider serviceProvider,
    ILogger<OutboxPublisherWorker> logger) : BackgroundService
{
    private const int BatchSize = 100;
    private const int MaxRetries = 3;
    private readonly PeriodicTimer _timer = new(TimeSpan.FromMilliseconds(200));

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("Outbox Publisher Worker initiated.");

        while (!stoppingToken.IsCancellationRequested && await _timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await ProcessOutboxBatchAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Unexpected exception during outbox batch processing.");
            }
        }
    }

    public async Task<int> ProcessOutboxBatchAsync(CancellationToken ct = default)
    {
        using var scope = serviceProvider.CreateScope();
        var messagePublisher = scope.ServiceProvider.GetRequiredService<IMessagePublisher>();
        var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var connectionString = configuration.GetConnectionString("Database")
            ?? throw new InvalidOperationException("Missing Database connection string.");

        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(ct);

        await using var transaction = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);

        const string selectSql = """
            SELECT id, type, payload, trace_id
            FROM outbox_messages
            WHERE processed_on_utc IS NULL
              AND retry_count < @MaxRetries
            ORDER BY occurred_on_utc ASC
            LIMIT @BatchSize
            FOR UPDATE SKIP LOCKED;
            """;

        var messagesToPublish = new List<(Guid Id, string Type, string Payload, string? TraceId)>();

        await using (var selectCmd = new NpgsqlCommand(selectSql, connection, transaction))
        {
            selectCmd.Parameters.AddWithValue("MaxRetries", MaxRetries);
            selectCmd.Parameters.AddWithValue("BatchSize", BatchSize);

            await using var reader = await selectCmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                messagesToPublish.Add((
                    reader.GetGuid(0),
                    reader.GetString(1),
                    reader.GetString(2),
                    reader.IsDBNull(3) ? null : reader.GetString(3)
                ));
            }
        }

        if (messagesToPublish.Count == 0)
        {
            await transaction.CommitAsync(ct);
            return 0;
        }

        var processedIds = new List<Guid>();

        foreach (var message in messagesToPublish)
        {
            try
            {
                await messagePublisher.PublishRawAsync(
                    message.Type,
                    message.Payload,
                    message.TraceId,
                    ct);

                processedIds.Add(message.Id);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to publish outbox message {MessageId}.", message.Id);

                const string errorSql = """
                    UPDATE outbox_messages
                    SET error = @Error,
                        retry_count = retry_count + 1
                    WHERE id = @Id;
                    """;

                await using var errorCmd = new NpgsqlCommand(errorSql, connection, transaction);
                errorCmd.Parameters.AddWithValue("Error", ex.Message);
                errorCmd.Parameters.AddWithValue("Id", message.Id);
                await errorCmd.ExecuteNonQueryAsync(ct);
                break;
            }
        }

        if (processedIds.Count != 0)
        {
            const string updateSql = """
                UPDATE outbox_messages
                SET processed_on_utc = @ProcessedOnUtc
                WHERE id = ANY(@Ids);
                """;

            await using var updateCmd = new NpgsqlCommand(updateSql, connection, transaction);
            updateCmd.Parameters.AddWithValue("ProcessedOnUtc", DateTimeOffset.UtcNow);
            updateCmd.Parameters.AddWithValue("Ids", processedIds.ToArray());
            await updateCmd.ExecuteNonQueryAsync(ct);
        }

        await transaction.CommitAsync(ct);
        return processedIds.Count;
    }

    public override void Dispose()
    {
        _timer.Dispose();
        base.Dispose();
    }
}
