using System.Text;
using CodeToClarity.CreationalPatterns.AbstractFactory;
using Microsoft.Extensions.Configuration;

namespace CodeToClarity.CreationalPatterns.Tests;

public class AbstractFactoryTests
{
    [Fact]
    public async Task AzureFactory_ProducesCoordinatedAzureStorageAndQueueFamily()
    {
        var config = new ConfigurationBuilder().Build();
        ICloudInfrastructureFactory factory = new AzureInfrastructureFactory(config);
        var mediaService = new MediaProcessingService(factory);

        await using var stream = new MemoryStream(Encoding.UTF8.GetBytes("video-payload"));
        var url = await mediaService.IngestMediaFileAsync("intro.mp4", stream);

        Assert.StartsWith("https://codetoclarity.blob.core.windows.net/media-raw/intro.mp4", url);
        Assert.IsType<AzureBlobStorageClient>(factory.CreateBlobStorageClient());
        Assert.IsType<AzureServiceBusQueueClient>(factory.CreateMessageQueueClient());
    }

    [Fact]
    public async Task AwsFactory_ProducesCoordinatedAwsS3AndSqsFamily()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AWS:BucketPrefix"] = "ctc-prod",
                ["AWS:Region"] = "us-east-1"
            })
            .Build();

        ICloudInfrastructureFactory factory = new AwsInfrastructureFactory(config);
        var mediaService = new MediaProcessingService(factory);

        await using var stream = new MemoryStream(Encoding.UTF8.GetBytes("thumbnail-bytes"));
        var url = await mediaService.IngestMediaFileAsync("thumb.png", stream);

        Assert.Equal("https://ctc-prod-media-raw.s3.amazonaws.com/thumb.png", url);
        Assert.IsType<AwsS3StorageClient>(factory.CreateBlobStorageClient());
        Assert.IsType<AwsSqsQueueClient>(factory.CreateMessageQueueClient());
    }
}
