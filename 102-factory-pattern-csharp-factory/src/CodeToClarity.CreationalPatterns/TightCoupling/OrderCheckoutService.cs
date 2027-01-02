using Microsoft.Extensions.Configuration;

namespace CodeToClarity.CreationalPatterns.TightCoupling;

public enum PaymentProviderType
{
    Stripe,
    PayPal
}

public record Order(Guid Id, decimal TotalAmount, string Currency);

public record PaymentReceipt(Guid OrderId, string TransactionId, bool IsSuccess, DateTime ProcessedAtUtc);

public record PaymentResult(bool IsSuccess, string TransactionId, string? ErrorMessage = null);

public interface IPaymentProcessor
{
    Task<PaymentResult> ProcessPaymentAsync(decimal amount, string currency, CancellationToken ct = default);
}

public class StripePaymentProcessor : IPaymentProcessor
{
    private readonly string _apiKey;
    private readonly int _timeoutSeconds;

    public StripePaymentProcessor(string apiKey, int timeoutSeconds)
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

    public PayPalPaymentProcessor(string clientId, string clientSecret, bool isSandbox)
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

public class OrderCheckoutService
{
    private readonly IConfiguration _configuration;

    public OrderCheckoutService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public async Task<PaymentReceipt> CompleteCheckoutAsync(
        Order order,
        PaymentProviderType providerType,
        CancellationToken cancellationToken)
    {
        // Tightly couples high-level checkout logic to concrete SDK constructors and config keys.
        IPaymentProcessor processor = providerType switch
        {
            PaymentProviderType.Stripe => new StripePaymentProcessor(
                _configuration["Stripe:SecretKey"] ?? throw new InvalidOperationException("Stripe:SecretKey is required."),
                int.Parse(_configuration["Stripe:Timeout"] ?? "30")),
            PaymentProviderType.PayPal => new PayPalPaymentProcessor(
                _configuration["PayPal:ClientId"] ?? throw new InvalidOperationException("PayPal:ClientId is required."),
                _configuration["PayPal:ClientSecret"] ?? throw new InvalidOperationException("PayPal:ClientSecret is required."),
                bool.Parse(_configuration["PayPal:Sandbox"] ?? "false")),
            _ => throw new NotSupportedException($"Payment provider {providerType} is not supported.")
        };

        var result = await processor.ProcessPaymentAsync(order.TotalAmount, order.Currency, cancellationToken);

        return new PaymentReceipt(order.Id, result.TransactionId, result.IsSuccess, DateTime.UtcNow);
    }
}
