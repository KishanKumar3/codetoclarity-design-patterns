using CodeToClarity.CreationalPatterns.ModernDi;
using CodeToClarity.CreationalPatterns.SimpleFactory;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace CodeToClarity.CreationalPatterns.Tests;

public class ModernDiAndGotchasTests
{
    [Fact]
    public async Task FactoryDelegate_ResolvesRequestedProviderWithinScope()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddPaymentFactories();
        await using var provider = services.BuildServiceProvider(validateScopes: true);
        using var scope = provider.CreateScope();

        var orderService = scope.ServiceProvider.GetRequiredService<OrderPaymentService>();
        var result = await orderService.ProcessOrderAsync(
            new Order(Guid.NewGuid(), 120m, "USD"),
            PaymentProviderType.PayPal);

        Assert.True(result.IsSuccess);
        Assert.StartsWith("pp_tx_", result.TransactionId);
    }

    [Fact]
    public async Task KeyedServices_BindControllerAndDynamicCheckout()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddPaymentFactories();
        await using var provider = services.BuildServiceProvider(validateScopes: true);
        using var scope = provider.CreateScope();

        var controller = scope.ServiceProvider.GetRequiredService<StripeBillingController>();
        var actionResult = await controller.Charge(new PaymentRequest(45m, "USD"), CancellationToken.None);
        var okResult = Assert.IsType<OkObjectResult>(actionResult);
        var paymentResult = Assert.IsType<PaymentResult>(okResult.Value);
        Assert.StartsWith("str_tx_", paymentResult.TransactionId);

        var dynamicCheckout = scope.ServiceProvider.GetRequiredService<DynamicCheckoutService>();
        var dynamicResult = await dynamicCheckout.ChargeCustomerAsync("paypal", 75m, "USD");
        Assert.StartsWith("pp_tx_", dynamicResult.TransactionId);

        await Assert.ThrowsAsync<NotSupportedException>(() =>
            dynamicCheckout.ChargeCustomerAsync("unknown", 10m, "USD"));
    }

    [Fact]
    public void ScopedGatewayFactory_FallsBackSafelyAndSupportsTryGet()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddPaymentFactories();
        using var provider = services.BuildServiceProvider(validateScopes: true);
        using var scope = provider.CreateScope();

        var gatewayFactory = scope.ServiceProvider.GetRequiredService<IPaymentGatewayFactory>();

        var fallbackProcessor = gatewayFactory.GetProcessor("nonexistent-key");
        Assert.IsType<StripePaymentProcessor>(fallbackProcessor);

        Assert.True(gatewayFactory.TryGetProcessor("paypal", out var paypalProcessor));
        Assert.IsType<PayPalPaymentProcessor>(paypalProcessor);

        Assert.False(gatewayFactory.TryGetProcessor("nonexistent-key", out var missingProcessor));
        Assert.Null(missingProcessor);
    }

    [Fact]
    public void CaptiveDependency_SingletonFactoryWithScopedDependency_ThrowsWhenValidatingScopes()
    {
        var services = new ServiceCollection();
        services.AddScoped<ScopedAuditContext>();
        services.AddSingleton<CaptivePaymentGatewayFactory>();

        var ex = Assert.Throws<AggregateException>(() =>
            services.BuildServiceProvider(new ServiceProviderOptions
            {
                ValidateScopes = true,
                ValidateOnBuild = true
            }));

        Assert.Contains(
            ex.InnerExceptions,
            inner => inner is InvalidOperationException && inner.Message.Contains("Cannot consume scoped service"));
    }

    [Fact]
    public void DisposableProduct_OwnedByDiScope_IsDisposedWhenScopeEnds()
    {
        var services = new ServiceCollection();
        services.AddKeyedScoped<IPaymentProcessor, DisposablePaymentClient>("disposable");
        using var provider = services.BuildServiceProvider(validateScopes: true);

        DisposablePaymentClient client;
        using (var scope = provider.CreateScope())
        {
            client = Assert.IsType<DisposablePaymentClient>(
                scope.ServiceProvider.GetRequiredKeyedService<IPaymentProcessor>("disposable"));
            Assert.False(client.IsDisposed);
        }

        Assert.True(client.IsDisposed);
    }
}
