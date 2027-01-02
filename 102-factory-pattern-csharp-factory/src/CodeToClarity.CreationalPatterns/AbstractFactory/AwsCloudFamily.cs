using Microsoft.Extensions.Configuration;

namespace CodeToClarity.CreationalPatterns.AbstractFactory;

public class AwsS3StorageClient : IBlobStorageClient
{
    private readonly string _bucketPrefix;

    public AwsS3StorageClient(string bucketPrefix) => _bucketPrefix = bucketPrefix;

    public Task<string> UploadFileAsync(string containerName, string fileName, Stream data, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult($"https://{_bucketPrefix}-{containerName}.s3.amazonaws.com/{fileName}");
    }
}

public class AwsSqsQueueClient : IMessageQueueClient
{
    private readonly string _region;
    private readonly List<(string QueueName, object? Message)> _published = [];

    public AwsSqsQueueClient(string region) => _region = region;

    public IReadOnlyList<(string QueueName, object? Message)> PublishedMessages => _published;

    public Task PublishMessageAsync<T>(string queueName, T message, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        _published.Add((queueName, message));
        return Task.CompletedTask;
    }
}

public class AwsInfrastructureFactory : ICloudInfrastructureFactory
{
    private readonly IConfiguration _config;

    public AwsInfrastructureFactory(IConfiguration config) => _config = config;

    public IBlobStorageClient CreateBlobStorageClient()
    {
        return new AwsS3StorageClient(_config["AWS:BucketPrefix"] ?? "codetoclarity");
    }

    public IMessageQueueClient CreateMessageQueueClient()
    {
        return new AwsSqsQueueClient(_config["AWS:Region"] ?? "us-east-1");
    }
}
