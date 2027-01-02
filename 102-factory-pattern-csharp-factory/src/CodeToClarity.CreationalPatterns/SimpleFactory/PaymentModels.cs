namespace CodeToClarity.CreationalPatterns.SimpleFactory;

public enum PaymentProviderType
{
    Stripe,
    PayPal
}

public record PaymentResult(bool IsSuccess, string TransactionId, string? ErrorMessage = null);

public interface IPaymentProcessor
{
    Task<PaymentResult> ProcessPaymentAsync(decimal amount, string currency, CancellationToken ct = default);
}
