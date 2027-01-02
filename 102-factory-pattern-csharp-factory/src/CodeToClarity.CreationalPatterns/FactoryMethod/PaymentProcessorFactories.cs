using Microsoft.Extensions.Configuration;

namespace CodeToClarity.CreationalPatterns.FactoryMethod;

public interface IPaymentProcessorFactory
{
    IPaymentProcessor CreateProcessor();
}

public class StripePaymentProcessorFactory : IPaymentProcessorFactory
{
    private readonly IConfiguration? _configuration;

    public StripePaymentProcessorFactory()
    {
    }

    public StripePaymentProcessorFactory(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public IPaymentProcessor CreateProcessor()
    {
        var apiKey = _configuration?["Stripe:SecretKey"] ?? "sk_live_prod_key";
        return new StripePaymentProcessor(apiKey);
    }
}

public class PayPalPaymentProcessorFactory : IPaymentProcessorFactory
{
    private readonly IConfiguration _configuration;

    public PayPalPaymentProcessorFactory(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public IPaymentProcessor CreateProcessor()
    {
        var clientId = _configuration["PayPal:ClientId"] ?? "pp_client_live";
        return new PayPalPaymentProcessor(clientId);
    }
}
