namespace CodeToClarity.CreationalPatterns.FactoryMethod;

public class OrderCheckoutService
{
    private readonly IPaymentProcessorFactory _factory;

    public OrderCheckoutService(IPaymentProcessorFactory factory)
    {
        _factory = factory;
    }

    public async Task<PaymentResult> ProcessOrderAsync(
        decimal amount,
        string currency,
        CancellationToken ct = default)
    {
        var processor = _factory.CreateProcessor();
        return await processor.ProcessPaymentAsync(amount, currency, ct);
    }
}
