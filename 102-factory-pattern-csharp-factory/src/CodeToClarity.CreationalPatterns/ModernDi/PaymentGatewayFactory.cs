using CodeToClarity.CreationalPatterns.SimpleFactory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CodeToClarity.CreationalPatterns.ModernDi;

public interface IPaymentGatewayFactory
{
    IPaymentProcessor GetProcessor(string providerKey);
    bool TryGetProcessor(string providerKey, out IPaymentProcessor? processor);
}

public class PaymentGatewayFactory : IPaymentGatewayFactory
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<PaymentGatewayFactory> _logger;

    public PaymentGatewayFactory(IServiceProvider serviceProvider, ILogger<PaymentGatewayFactory> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public IPaymentProcessor GetProcessor(string providerKey)
    {
        var processor = _serviceProvider.GetKeyedService<IPaymentProcessor>(providerKey);

        if (processor is null)
        {
            _logger.LogWarning("Requested unconfigured payment gateway: {Key}. Falling back to Stripe.", providerKey);
            processor = _serviceProvider.GetRequiredKeyedService<IPaymentProcessor>("stripe");
        }

        return processor;
    }

    public bool TryGetProcessor(string providerKey, out IPaymentProcessor? processor)
    {
        processor = _serviceProvider.GetKeyedService<IPaymentProcessor>(providerKey);
        return processor is not null;
    }
}
