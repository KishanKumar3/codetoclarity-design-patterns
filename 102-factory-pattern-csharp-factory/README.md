# The Factory Pattern in C#: Factory Method vs Abstract Factory

Runnable companion code, unit tests, and BenchmarkDotNet suite for [The Factory Pattern in C#: Factory Method vs Abstract Factory](https://www.codetoclarity.in/read/factory-pattern-csharp-factory-method-abstract-factory).

## Concept-to-Code Map

| Blog Section / Concept | Implementation |
| :--- | :--- |
| Tight Coupling Anti-Pattern (`new` inside service) | [`TightCoupling/OrderCheckoutService.cs`](./src/CodeToClarity.CreationalPatterns/TightCoupling/OrderCheckoutService.cs) |
| Simple Factory Idiom | [`SimplePaymentProcessorFactory.cs`](./src/CodeToClarity.CreationalPatterns/SimpleFactory/SimplePaymentProcessorFactory.cs) |
| Factory Method Pattern (`IPaymentProcessorFactory`) | [`PaymentProcessorFactories.cs`](./src/CodeToClarity.CreationalPatterns/FactoryMethod/PaymentProcessorFactories.cs) |
| Open/Closed Extension (`AdyenPaymentProcessorFactory`) | [`AdyenExtension.cs`](./src/CodeToClarity.CreationalPatterns/FactoryMethod/AdyenExtension.cs) |
| Abstract Factory (`ICloudInfrastructureFactory`, Azure & AWS families) | [`AbstractFactory/`](./src/CodeToClarity.CreationalPatterns/AbstractFactory) |
| Modern .NET DI: `Func<TKey, TService>` Delegates | [`FactoryDelegates.cs`](./src/CodeToClarity.CreationalPatterns/ModernDi/FactoryDelegates.cs) |
| Modern .NET 8/9 DI: `[FromKeyedServices]` & `GetKeyedService` | [`KeyedPaymentServices.cs`](./src/CodeToClarity.CreationalPatterns/ModernDi/KeyedPaymentServices.cs) |
| Dedicated Scoped Gateway Factory (`GetProcessor` fallback + `TryGetProcessor`) | [`PaymentGatewayFactory.cs`](./src/CodeToClarity.CreationalPatterns/ModernDi/PaymentGatewayFactory.cs) |
| Captive Dependency & `IDisposable` Lifetime Tests | [`ModernDiAndGotchasTests.cs`](./tests/CodeToClarity.CreationalPatterns.Tests/ModernDiAndGotchasTests.cs) |
| BenchmarkDotNet Allocation & Dispatch Overhead | [`FactoryPerformanceBenchmarks.cs`](./src/CodeToClarity.CreationalPatterns.Benchmarks/FactoryPerformanceBenchmarks.cs) |

## Prerequisites

- .NET 9.0 SDK

## Quickstart

```bash
dotnet build -c Release --nologo
dotnet test -c Release --no-build --nologo
dotnet run --project src/CodeToClarity.CreationalPatterns.Benchmarks -c Release -- --summary
```
