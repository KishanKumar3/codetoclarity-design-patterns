using Microsoft.Extensions.Configuration;

namespace CodeToClarity.CreationalPatterns.FactoryMethod;

public class AdyenPaymentProcessor : IPaymentProcessor
{
    private readonly string _merchantAccount;

    public AdyenPaymentProcessor(string merchantAccount) => _merchantAccount = merchantAccount;

    public Task<PaymentResult> ProcessPaymentAsync(decimal amount, string currency, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult(new PaymentResult(true, $"adyen_{Guid.NewGuid():N}"));
    }
}

public class AdyenPaymentProcessorFactory : IPaymentProcessorFactory
{
    private readonly IConfiguration _config;

    public AdyenPaymentProcessorFactory(IConfiguration config) => _config = config;

    public IPaymentProcessor CreateProcessor()
    {
        var account = _config["Adyen:MerchantAccount"] ?? "default_account";
        return new AdyenPaymentProcessor(account);
    }
}
