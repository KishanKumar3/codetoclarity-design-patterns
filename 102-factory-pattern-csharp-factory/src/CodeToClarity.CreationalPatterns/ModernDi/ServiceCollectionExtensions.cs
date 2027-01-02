using CodeToClarity.CreationalPatterns.SimpleFactory;
using Microsoft.Extensions.DependencyInjection;

namespace CodeToClarity.CreationalPatterns.ModernDi;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddPaymentFactories(this IServiceCollection services)
    {
        services.AddScoped<StripePaymentProcessor>(_ => new StripePaymentProcessor("sk_live_di", 30));
        services.AddScoped<PayPalPaymentProcessor>(_ => new PayPalPaymentProcessor("client_di", "secret_di", true));

        services.AddTransient<Func<PaymentProviderType, IPaymentProcessor>>(sp => key =>
        {
            return key switch
            {
                PaymentProviderType.Stripe => sp.GetRequiredService<StripePaymentProcessor>(),
                PaymentProviderType.PayPal => sp.GetRequiredService<PayPalPaymentProcessor>(),
                _ => throw new NotSupportedException($"Provider {key} not registered.")
            };
        });

        services.AddKeyedScoped<IPaymentProcessor>("stripe", (_, _) => new StripePaymentProcessor("sk_live_keyed", 30));
        services.AddKeyedScoped<IPaymentProcessor>("paypal", (_, _) => new PayPalPaymentProcessor("client_keyed", "secret_keyed", true));

        services.AddScoped<IPaymentGatewayFactory, PaymentGatewayFactory>();
        services.AddScoped<OrderPaymentService>();
        services.AddScoped<DynamicCheckoutService>();
        services.AddScoped<StripeBillingController>();

        return services;
    }
}
