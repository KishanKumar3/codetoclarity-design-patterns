using Microsoft.Extensions.Configuration;

namespace CodeToClarity.CreationalPatterns.SimpleFactory;

public class SimplePaymentProcessorFactory
{
    private readonly IConfiguration _configuration;

    public SimplePaymentProcessorFactory(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public IPaymentProcessor Create(PaymentProviderType providerType)
    {
        return providerType switch
        {
            PaymentProviderType.Stripe => new StripePaymentProcessor(
                _configuration["Stripe:SecretKey"] ?? "sk_test_default",
                int.Parse(_configuration["Stripe:Timeout"] ?? "30")),

            PaymentProviderType.PayPal => new PayPalPaymentProcessor(
                _configuration["PayPal:ClientId"] ?? "client_default",
                _configuration["PayPal:ClientSecret"] ?? "secret_default",
                bool.Parse(_configuration["PayPal:Sandbox"] ?? "true")),

            _ => throw new ArgumentOutOfRangeException(
                nameof(providerType),
                providerType,
                $"Unsupported payment provider: {providerType}")
        };
    }

    public static IPaymentProcessor CreateFast(string providerKey)
    {
        return providerKey switch
        {
            "stripe" => new StripePaymentProcessor("key_live"),
            "paypal" => new PayPalPaymentProcessor("client_live", "secret_live"),
            _ => throw new ArgumentOutOfRangeException(nameof(providerKey), providerKey, $"Unsupported provider: {providerKey}")
        };
    }
}
