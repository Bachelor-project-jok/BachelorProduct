namespace BachelorProduct.Benchmarks.Models;

public sealed class BenchmarkResult
{
    public DateTimeOffset Timestamp { get; set; }
    public string Mechanism { get; set; } = "";
    public string Operation { get; set; } = "";
    public string BenchmarkType { get; set; } = "";
    public string ConnectionStrategy { get; set; } = "";
    public int Repetition { get; set; }
    public int ConcurrentClients { get; set; }
    public long TotalRequests { get; set; }
    public long SuccessfulRequests { get; set; }
    public long FailedRequests { get; set; }
    public long Timeouts { get; set; }
    public double ErrorRate { get; set; }
    public double MeanLatencyMs { get; set; }
    public double MedianLatencyMs { get; set; }
    public double P95LatencyMs { get; set; }
    public double P99LatencyMs { get; set; }
    public double MinimumLatencyMs { get; set; }
    public double MaximumLatencyMs { get; set; }
    public double StandardDeviationMs { get; set; }
    public double ThroughputRequestsPerSecond { get; set; }
    public double BenchmarkAverageCpuPercent { get; set; }
    public double BenchmarkPeakCpuPercent { get; set; }
    public double WorkerAverageCpuPercent { get; set; }
    public double WorkerPeakCpuPercent { get; set; }
    public double BenchmarkAverageWorkingSetMb { get; set; }
    public double BenchmarkPeakWorkingSetMb { get; set; }
    public double WorkerAverageWorkingSetMb { get; set; }
    public double WorkerPeakWorkingSetMb { get; set; }
    public double TotalExecutionTimeSeconds { get; set; }
}
