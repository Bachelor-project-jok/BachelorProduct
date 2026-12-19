namespace BachelorProduct.Benchmarks.Models;

public sealed class BenchmarkConfiguration
{
    public int[] ClientCounts { get; set; } = [1, 5, 10];
    public int RequestsPerClient { get; set; } = 1000;
    public int WarmupRequests { get; set; } = 100;
    public int Repetitions { get; set; } = 5;
    public int TimeoutSeconds { get; set; } = 10;
    public string LoginUsername { get; set; } = "user1";
    public string LoginPassword { get; set; } = "password1";
    public string ResultsDirectory { get; set; } = "benchmark-results";
}
