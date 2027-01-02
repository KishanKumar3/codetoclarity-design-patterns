namespace CodeToClarity.CreationalPatterns.SimpleFactory;

public class OrderCheckoutService
{
    private readonly SimplePaymentProcessorFactory _factory;

    public OrderCheckoutService(SimplePaymentProcessorFactory factory)
    {
        _factory = factory;
    }

    public async Task<PaymentResult> ExecutePaymentAsync(
        decimal amount,
        string currency,
        PaymentProviderType providerType,
        CancellationToken ct = default)
    {
        var processor = _factory.Create(providerType);
        return await processor.ProcessPaymentAsync(amount, currency, ct);
    }
}
