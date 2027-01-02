namespace CodeToClarity.CreationalPatterns.FactoryMethod;

public record PaymentResult(bool IsSuccess, string TransactionId, string? ErrorMessage = null);

public interface IPaymentProcessor
{
    Task<PaymentResult> ProcessPaymentAsync(decimal amount, string currency, CancellationToken ct = default);
}

public class StripePaymentProcessor : IPaymentProcessor
{
    private readonly string _apiKey;
    private readonly int _timeoutSeconds;

    public StripePaymentProcessor(string apiKey, int timeoutSeconds = 30)
    {
        _apiKey = apiKey;
        _timeoutSeconds = timeoutSeconds;
    }

    public Task<PaymentResult> ProcessPaymentAsync(decimal amount, string currency, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult(new PaymentResult(true, $"stripe_{Guid.NewGuid():N}"));
    }
}

public class PayPalPaymentProcessor : IPaymentProcessor
{
    private readonly string _clientId;

    public PayPalPaymentProcessor(string clientId) => _clientId = clientId;

    public Task<PaymentResult> ProcessPaymentAsync(decimal amount, string currency, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult(new PaymentResult(true, $"paypal_{Guid.NewGuid():N}"));
    }
}
