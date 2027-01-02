using BenchmarkDotNet.Attributes;
using CodeToClarity.CreationalPatterns.FactoryMethod;
using CodeToClarity.CreationalPatterns.SimpleFactory;
using Microsoft.Extensions.DependencyInjection;
using FmIPaymentProcessor = CodeToClarity.CreationalPatterns.FactoryMethod.IPaymentProcessor;
using FmStripePaymentProcessor = CodeToClarity.CreationalPatterns.FactoryMethod.StripePaymentProcessor;
using FmPayPalPaymentProcessor = CodeToClarity.CreationalPatterns.FactoryMethod.PayPalPaymentProcessor;
using SfIPaymentProcessor = CodeToClarity.CreationalPatterns.SimpleFactory.IPaymentProcessor;
using SfStripePaymentProcessor = CodeToClarity.CreationalPatterns.SimpleFactory.StripePaymentProcessor;

namespace CodeToClarity.CreationalPatterns.Benchmarks;

[MemoryDiagnoser]
public class FactoryPerformanceBenchmarks
{
    private IServiceProvider _serviceProvider = null!;
    private IPaymentProcessorFactory _factoryMethod = null!;
    private Func<string, FmIPaymentProcessor> _factoryDelegate = null!;

    [GlobalSetup]
    public void Setup()
    {
        var services = new ServiceCollection();

        services.AddKeyedTransient<FmIPaymentProcessor>("stripe", (_, _) => new FmStripePaymentProcessor("key_live"));
        services.AddKeyedTransient<FmIPaymentProcessor>("paypal", (_, _) => new FmPayPalPaymentProcessor("client_live"));

        _factoryMethod = new StripePaymentProcessorFactory();

        _factoryDelegate = key => key switch
        {
            "stripe" => new FmStripePaymentProcessor("key_live"),
            _ => new FmPayPalPaymentProcessor("client_live")
        };

        _serviceProvider = services.BuildServiceProvider();
    }

    [GlobalCleanup]
    public void Cleanup()
    {
        if (_serviceProvider is IDisposable disposable)
        {
            disposable.Dispose();
        }
    }

    [Benchmark(Baseline = true)]
    public FmIPaymentProcessor DirectNew()
    {
        return new FmStripePaymentProcessor("key_live");
    }

    [Benchmark]
    public SfIPaymentProcessor SimpleFactory()
    {
        return SimplePaymentProcessorFactory.CreateFast("stripe");
    }

    [Benchmark]
    public FmIPaymentProcessor FactoryMethod()
    {
        return _factoryMethod.CreateProcessor();
    }

    [Benchmark]
    public FmIPaymentProcessor FactoryDelegate()
    {
        return _factoryDelegate("stripe");
    }

    [Benchmark]
    public FmIPaymentProcessor KeyedServiceResolution()
    {
        return _serviceProvider.GetRequiredKeyedService<FmIPaymentProcessor>("stripe");
    }
}
