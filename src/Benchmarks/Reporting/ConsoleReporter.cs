using BachelorProduct.Benchmarks.Models;

namespace BachelorProduct.Benchmarks.Reporting;

public static class ConsoleReporter
{
    public static void Print(BenchmarkResult result) => Console.WriteLine(
        $"{result.Mechanism,-12} {result.Operation,-12} clients={result.ConcurrentClients,2} rep={result.Repetition} " +
        $"ok={result.SuccessfulRequests}/{result.TotalRequests} mean={result.MeanLatencyMs:F3}ms " +
        $"p95={result.P95LatencyMs:F3}ms throughput={result.ThroughputRequestsPerSecond:F1}/s " +
        $"cpu bench/worker={result.BenchmarkAverageCpuPercent:F1}/{result.WorkerAverageCpuPercent:F1}% " +
        $"ws bench/worker={result.BenchmarkAverageWorkingSetMb:F1}/{result.WorkerAverageWorkingSetMb:F1}MB");
}
