namespace CodeToClarity.CreationalPatterns.SimpleFactory;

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
        return Task.FromResult(new PaymentResult(true, $"str_tx_{Guid.NewGuid():N}"));
    }
}

public class PayPalPaymentProcessor : IPaymentProcessor
{
    private readonly string _clientId;
    private readonly string _clientSecret;
    private readonly bool _isSandbox;

    public PayPalPaymentProcessor(string clientId, string clientSecret, bool isSandbox = true)
    {
        _clientId = clientId;
        _clientSecret = clientSecret;
        _isSandbox = isSandbox;
    }

    public Task<PaymentResult> ProcessPaymentAsync(decimal amount, string currency, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult(new PaymentResult(true, $"pp_tx_{Guid.NewGuid():N}"));
    }
}
