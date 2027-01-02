using Microsoft.Extensions.Configuration;

namespace CodeToClarity.CreationalPatterns.AbstractFactory;

public class AzureBlobStorageClient : IBlobStorageClient
{
    private readonly string _connectionString;

    public AzureBlobStorageClient(string connectionString) => _connectionString = connectionString;

    public Task<string> UploadFileAsync(string containerName, string fileName, Stream data, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult($"https://codetoclarity.blob.core.windows.net/{containerName}/{fileName}");
    }
}

public class AzureServiceBusQueueClient : IMessageQueueClient
{
    private readonly string _namespace;
    private readonly List<(string QueueName, object? Message)> _published = [];

    public AzureServiceBusQueueClient(string ns) => _namespace = ns;

    public IReadOnlyList<(string QueueName, object? Message)> PublishedMessages => _published;

    public Task PublishMessageAsync<T>(string queueName, T message, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        _published.Add((queueName, message));
        return Task.CompletedTask;
    }
}

public class AzureInfrastructureFactory : ICloudInfrastructureFactory
{
    private readonly IConfiguration _config;

    public AzureInfrastructureFactory(IConfiguration config) => _config = config;

    public IBlobStorageClient CreateBlobStorageClient()
    {
        return new AzureBlobStorageClient(_config["Azure:StorageConnection"] ?? "DefaultAzureStorage");
    }

    public IMessageQueueClient CreateMessageQueueClient()
    {
        return new AzureServiceBusQueueClient(_config["Azure:ServiceBusNamespace"] ?? "DefaultServiceBus");
    }
}
