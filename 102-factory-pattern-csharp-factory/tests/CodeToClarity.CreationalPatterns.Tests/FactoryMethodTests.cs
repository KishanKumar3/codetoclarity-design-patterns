using CodeToClarity.CreationalPatterns.FactoryMethod;
using Microsoft.Extensions.Configuration;

namespace CodeToClarity.CreationalPatterns.Tests;

public class MockPaymentProcessor : IPaymentProcessor
{
    public bool WasCalled { get; private set; }
    public decimal LastAmount { get; private set; }

    public Task<PaymentResult> ProcessPaymentAsync(decimal amount, string currency, CancellationToken ct = default)
    {
        WasCalled = true;
        LastAmount = amount;
        return Task.FromResult(new PaymentResult(true, "mock_tx_12345"));
    }
}

public class MockPaymentProcessorFactory : IPaymentProcessorFactory
{
    public MockPaymentProcessor CreatedProcessor { get; } = new();

    public IPaymentProcessor CreateProcessor() => CreatedProcessor;
}

public class FactoryMethodTests
{
    [Fact]
    public async Task ProcessOrderAsync_WithMockCreator_IsolatesBusinessLogic()
    {
        var mockFactory = new MockPaymentProcessorFactory();
        var checkoutService = new OrderCheckoutService(mockFactory);

        var result = await checkoutService.ProcessOrderAsync(149.99m, "USD", CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("mock_tx_12345", result.TransactionId);
        Assert.True(mockFactory.CreatedProcessor.WasCalled);
        Assert.Equal(149.99m, mockFactory.CreatedProcessor.LastAmount);
    }

    [Fact]
    public async Task AdyenExtension_WorksWithoutModifyingExistingCreators()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Adyen:MerchantAccount"] = "CodeToClarity_EU"
            })
            .Build();

        IPaymentProcessorFactory factory = new AdyenPaymentProcessorFactory(config);
        var checkoutService = new OrderCheckoutService(factory);

        var result = await checkoutService.ProcessOrderAsync(80.00m, "EUR", CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.StartsWith("adyen_", result.TransactionId);
    }

    [Fact]
    public async Task ConcreteFactories_ProduceExpectedProcessorTypes()
    {
        var config = new ConfigurationBuilder().Build();

        var stripe = new StripePaymentProcessorFactory(config).CreateProcessor();
        var paypal = new PayPalPaymentProcessorFactory(config).CreateProcessor();

        Assert.IsType<StripePaymentProcessor>(stripe);
        Assert.IsType<PayPalPaymentProcessor>(paypal);

        var stripeResult = await stripe.ProcessPaymentAsync(10m, "USD");
        var paypalResult = await paypal.ProcessPaymentAsync(10m, "USD");

        Assert.StartsWith("stripe_", stripeResult.TransactionId);
        Assert.StartsWith("paypal_", paypalResult.TransactionId);
    }
}
