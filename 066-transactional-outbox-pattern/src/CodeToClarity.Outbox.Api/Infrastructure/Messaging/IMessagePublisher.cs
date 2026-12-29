namespace CodeToClarity.Infrastructure.Messaging;

using System.Collections.Concurrent;

public interface IMessagePublisher
{
    Task PublishRawAsync(string type, string payload, string? traceId, CancellationToken ct);
}

public sealed record PublishedEnvelope(string Type, string Payload, string? TraceId, DateTimeOffset PublishedAtUtc);

public sealed class InMemoryMessagePublisher : IMessagePublisher
{
    private readonly ConcurrentQueue<PublishedEnvelope> _published = new();
    private volatile Exception? _nextFault;

    public IReadOnlyCollection<PublishedEnvelope> Published => _published.ToArray();

    public void FailNextPublish(Exception exception) => _nextFault = exception;

    public Task PublishRawAsync(string type, string payload, string? traceId, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var fault = Interlocked.Exchange(ref _nextFault, null);
        if (fault is not null)
        {
            throw fault;
        }

        _published.Enqueue(new PublishedEnvelope(type, payload, traceId, DateTimeOffset.UtcNow));
        return Task.CompletedTask;
    }
}
