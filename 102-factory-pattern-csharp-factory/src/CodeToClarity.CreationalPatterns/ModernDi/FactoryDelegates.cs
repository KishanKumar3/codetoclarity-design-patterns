using CodeToClarity.CreationalPatterns.SimpleFactory;

namespace CodeToClarity.CreationalPatterns.ModernDi;

public record Order(Guid Id, decimal TotalAmount, string Currency);

public class OrderPaymentService
{
    private readonly Func<PaymentProviderType, IPaymentProcessor> _paymentFactory;

    public OrderPaymentService(Func<PaymentProviderType, IPaymentProcessor> paymentFactory)
    {
        _paymentFactory = paymentFactory;
    }

    public async Task<PaymentResult> ProcessOrderAsync(
        Order order,
        PaymentProviderType provider,
        CancellationToken ct = default)
    {
        var processor = _paymentFactory(provider);
        return await processor.ProcessPaymentAsync(order.TotalAmount, order.Currency, ct);
    }
}
