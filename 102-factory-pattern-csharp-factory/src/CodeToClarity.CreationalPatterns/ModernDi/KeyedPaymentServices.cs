using CodeToClarity.CreationalPatterns.SimpleFactory;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace CodeToClarity.CreationalPatterns.ModernDi;

public record PaymentRequest(decimal Amount, string Currency);

[ApiController]
[Route("api/billing")]
public class StripeBillingController : ControllerBase
{
    private readonly IPaymentProcessor _stripeProcessor;

    public StripeBillingController([FromKeyedServices("stripe")] IPaymentProcessor stripeProcessor)
    {
        _stripeProcessor = stripeProcessor;
    }

    [HttpPost("charge")]
    public async Task<IActionResult> Charge(PaymentRequest request, CancellationToken ct)
    {
        var result = await _stripeProcessor.ProcessPaymentAsync(request.Amount, request.Currency, ct);
        return Ok(result);
    }
}

public class DynamicCheckoutService
{
    private readonly IServiceProvider _serviceProvider;

    public DynamicCheckoutService(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public async Task<PaymentResult> ChargeCustomerAsync(
        string providerKey,
        decimal amount,
        string currency,
        CancellationToken ct = default)
    {
        var processor = _serviceProvider.GetKeyedService<IPaymentProcessor>(providerKey)
            ?? throw new NotSupportedException($"No payment processor registered for key: '{providerKey}'");

        return await processor.ProcessPaymentAsync(amount, currency, ct);
    }
}
