using BenchmarkDotNet.Columns;
using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Diagnosers;
using BenchmarkDotNet.Exporters;
using BenchmarkDotNet.Jobs;
using BenchmarkDotNet.Loggers;
using BenchmarkDotNet.Running;
using BenchmarkDotNet.Validators;
using CodeToClarity.CreationalPatterns.Benchmarks;

if (args.Contains("--summary"))
{
    var config = ManualConfig.CreateEmpty()
        .AddJob(Job.ShortRun)
        .AddColumnProvider(DefaultColumnProviders.Instance)
        .AddDiagnoser(MemoryDiagnoser.Default)
        .AddValidator(JitOptimizationsValidator.DontFailOnError)
        .AddLogger(NullLogger.Instance);

    var summary = BenchmarkRunner.Run<FactoryPerformanceBenchmarks>(config);
    ConsoleLogger.Default.WriteLineHeader($"BenchmarkDotNet v0.14.0, {Environment.OSVersion}, .NET {Environment.Version}");
    MarkdownExporter.Console.ExportToLog(summary, ConsoleLogger.Default);
    return;
}

BenchmarkSwitcher.FromAssembly(typeof(FactoryPerformanceBenchmarks).Assembly).Run(args);
