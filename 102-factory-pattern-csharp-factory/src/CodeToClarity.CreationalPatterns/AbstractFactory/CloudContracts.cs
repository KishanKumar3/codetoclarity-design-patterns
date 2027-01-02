namespace CodeToClarity.CreationalPatterns.AbstractFactory;

public interface IBlobStorageClient
{
    Task<string> UploadFileAsync(string containerName, string fileName, Stream data, CancellationToken ct = default);
}

public interface IMessageQueueClient
{
    Task PublishMessageAsync<T>(string queueName, T message, CancellationToken ct = default);
}

public interface ICloudInfrastructureFactory
{
    IBlobStorageClient CreateBlobStorageClient();
    IMessageQueueClient CreateMessageQueueClient();
}
