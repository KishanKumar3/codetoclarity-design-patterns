using CodeToClarity.CreationalPatterns.SimpleFactory;

namespace CodeToClarity.CreationalPatterns.ModernDi;

public class DisposablePaymentClient : IPaymentProcessor, IDisposable
{
    public bool IsDisposed { get; private set; }

    public Task<PaymentResult> ProcessPaymentAsync(decimal amount, string currency, CancellationToken ct = default)
    {
        ObjectDisposedException.ThrowIf(IsDisposed, this);
        return Task.FromResult(new PaymentResult(true, $"disp_tx_{Guid.NewGuid():N}"));
    }

    public void Dispose()
    {
        IsDisposed = true;
    }
}

public class ScopedAuditContext
{
    public Guid CorrelationId { get; } = Guid.NewGuid();
}

// Demonstrates the captive dependency anti-pattern when registered as Singleton alongside a Scoped dependency.
public class CaptivePaymentGatewayFactory
{
    public ScopedAuditContext AuditContext { get; }

    public CaptivePaymentGatewayFactory(ScopedAuditContext auditContext)
    {
        AuditContext = auditContext;
    }
}
