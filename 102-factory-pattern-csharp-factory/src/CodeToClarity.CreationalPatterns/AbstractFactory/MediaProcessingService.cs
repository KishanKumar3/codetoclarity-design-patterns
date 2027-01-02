namespace CodeToClarity.CreationalPatterns.AbstractFactory;

public record MediaUploadCompletedEvent(string FileUrl, long SizeBytes, DateTime UploadedAt);

public class MediaProcessingService
{
    private readonly IBlobStorageClient _storageClient;
    private readonly IMessageQueueClient _queueClient;

    public MediaProcessingService(ICloudInfrastructureFactory factory)
    {
        // Both clients are bound to the same cloud provider family at construction time.
        _storageClient = factory.CreateBlobStorageClient();
        _queueClient = factory.CreateMessageQueueClient();
    }

    public async Task<string> IngestMediaFileAsync(
        string fileName,
        Stream fileStream,
        CancellationToken ct = default)
    {
        var publicUrl = await _storageClient.UploadFileAsync("media-raw", fileName, fileStream, ct);

        var completionEvent = new MediaUploadCompletedEvent(publicUrl, fileStream.Length, DateTime.UtcNow);
        await _queueClient.PublishMessageAsync("media-notifications", completionEvent, ct);

        return publicUrl;
    }
}
