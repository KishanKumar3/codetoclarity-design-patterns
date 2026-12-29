# Transactional Outbox Pattern in .NET: Reliable Event Publishing

Runnable companion lab for [Transactional Outbox Pattern in .NET: Reliable Event Publishing](https://www.codetoclarity.in/read/transactional-outbox-pattern-distributed-systems-dotnet).

## Concept-to-Code Map

| Blog Section / Concept | Implementation |
| :--- | :--- |
| PostgreSQL Outbox, Partial Index, Inbox & Billing Schema | [`sql/01-schema.sql`](./sql/01-schema.sql) |
| Domain Event Interception in EF Core (`SaveChangesAsync`) | [`CodeToClarityDbContext.cs`](./src/CodeToClarity.Outbox.Api/Infrastructure/Persistence/CodeToClarityDbContext.cs) |
| Polling Publisher Worker (`FOR UPDATE SKIP LOCKED` + Poison Quarantine) | [`OutboxPublisherWorker.cs`](./src/CodeToClarity.Outbox.Api/Infrastructure/BackgroundWorkers/OutboxPublisherWorker.cs) |
| Change Data Capture (CDC) Debezium EventRouter Config | [`cdc/debezium-outbox-connector.json`](./cdc/debezium-outbox-connector.json) |
| Transactional Inbox Idempotent Consumer | [`IdempotentOrderCreatedConsumer.cs`](./src/CodeToClarity.Outbox.Api/Consumers/IdempotentOrderCreatedConsumer.cs) |
| Direct Save vs. Outbox BenchmarkDotNet Suite | [`OutboxBenchmark.cs`](./src/CodeToClarity.Outbox.Benchmarks/OutboxBenchmark.cs) |
| 20-Worker `SKIP LOCKED` Contention Benchmark | [`Program.cs`](./src/CodeToClarity.Outbox.Benchmarks/Program.cs) |
| Atomicity, Rollback, Concurrency & Inbox Integration Tests | [`OutboxIntegrationTests.cs`](./tests/CodeToClarity.Outbox.Tests/OutboxIntegrationTests.cs) |

## Prerequisites

- .NET 9.0 SDK
- Docker (for PostgreSQL 17)

## Quickstart

```bash
docker compose up -d --wait
dotnet test -c Release --nologo
dotnet run --project src/CodeToClarity.Outbox.Benchmarks -c Release -- --skip-locked-demo
dotnet run --project src/CodeToClarity.Outbox.Benchmarks -c Release -- --summary
```
