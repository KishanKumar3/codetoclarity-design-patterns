using CodeToClarity.CreationalPatterns.SimpleFactory;
using Microsoft.Extensions.Configuration;

namespace CodeToClarity.CreationalPatterns.Tests;

public class SimpleFactoryTests
{
    private static IConfiguration BuildConfig() =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Stripe:SecretKey"] = "sk_test_simple",
                ["PayPal:ClientId"] = "pp_id",
                ["PayPal:ClientSecret"] = "pp_secret"
            })
            .Build();

    [Theory]
    [InlineData(PaymentProviderType.Stripe, "str_tx_")]
    [InlineData(PaymentProviderType.PayPal, "pp_tx_")]
    public async Task ExecutePaymentAsync_RoutesToExpectedProvider(PaymentProviderType provider, string expectedPrefix)
    {
        var factory = new SimplePaymentProcessorFactory(BuildConfig());
        var service = new OrderCheckoutService(factory);

        var result = await service.ExecutePaymentAsync(49.99m, "USD", provider);

        Assert.True(result.IsSuccess);
        Assert.StartsWith(expectedPrefix, result.TransactionId);
    }

    [Fact]
    public void Create_WithUnsupportedProvider_ThrowsArgumentOutOfRangeException()
    {
        var factory = new SimplePaymentProcessorFactory(BuildConfig());

        Assert.Throws<ArgumentOutOfRangeException>(() => factory.Create((PaymentProviderType)999));
    }

    [Fact]
    public void CreateFast_ReturnsCorrectConcreteImplementation()
    {
        Assert.IsType<StripePaymentProcessor>(SimplePaymentProcessorFactory.CreateFast("stripe"));
        Assert.IsType<PayPalPaymentProcessor>(SimplePaymentProcessorFactory.CreateFast("paypal"));
    }
}
