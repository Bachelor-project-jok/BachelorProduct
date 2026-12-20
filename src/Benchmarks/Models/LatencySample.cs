namespace BachelorProduct.Benchmarks.Models;

public sealed class LatencySample
{
    public DateTimeOffset Timestamp { get; set; }
    public string Mechanism { get; set; } = "";
    public string Operation { get; set; } = "";
    public string ConnectionStrategy { get; set; } = "";
    public int Repetition { get; set; }
    public int ConcurrentClients { get; set; }
    public int RequestNumber { get; set; }
    public bool Succeeded { get; set; }
    public double LatencyMs { get; set; }
}
