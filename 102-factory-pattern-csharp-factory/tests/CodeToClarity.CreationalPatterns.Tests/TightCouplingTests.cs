using CodeToClarity.CreationalPatterns.TightCoupling;
using Microsoft.Extensions.Configuration;

namespace CodeToClarity.CreationalPatterns.Tests;

public class TightCouplingTests
{
    private static IConfiguration BuildConfig() =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Stripe:SecretKey"] = "sk_test_123",
                ["Stripe:Timeout"] = "15",
                ["PayPal:ClientId"] = "pp_client",
                ["PayPal:ClientSecret"] = "pp_secret",
                ["PayPal:Sandbox"] = "true"
            })
            .Build();

    [Fact]
    public async Task CompleteCheckoutAsync_WithStripe_ReturnsStripeReceipt()
    {
        var service = new OrderCheckoutService(BuildConfig());
        var order = new Order(Guid.NewGuid(), 99.50m, "USD");

        var receipt = await service.CompleteCheckoutAsync(order, PaymentProviderType.Stripe, CancellationToken.None);

        Assert.True(receipt.IsSuccess);
        Assert.StartsWith("str_tx_", receipt.TransactionId);
        Assert.Equal(order.Id, receipt.OrderId);
    }

    [Fact]
    public async Task CompleteCheckoutAsync_MissingStripeKey_ThrowsInvalidOperationException()
    {
        var emptyConfig = new ConfigurationBuilder().Build();
        var service = new OrderCheckoutService(emptyConfig);
        var order = new Order(Guid.NewGuid(), 25m, "USD");

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.CompleteCheckoutAsync(order, PaymentProviderType.Stripe, CancellationToken.None));
    }
}
