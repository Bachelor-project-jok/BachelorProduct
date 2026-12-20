using System.Diagnostics;
using BachelorProduct.Benchmarks.Benchmarks;
using BachelorProduct.Benchmarks.Models;
using BachelorProduct.Benchmarks.Reporting;
using Grpc.Net.Client;
using Microsoft.Extensions.Configuration;

if (Environment.Is64BitProcess is false)
    throw new PlatformNotSupportedException("Run Benchmarks as an x64 process.");

var configuration = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: false)
    .AddEnvironmentVariables()
    .Build();
var options = configuration.GetSection("Benchmark").Get<BenchmarkConfiguration>() ?? new();
if (options.ClientCounts.Length == 0 || options.ClientCounts.Any(c => c < 1) || options.RequestsPerClient < 1 ||
    options.WarmupRequests < 0 || options.Repetitions < 1 || options.TimeoutSeconds < 1)
    throw new InvalidOperationException("Benchmark settings must use positive client, request, repetition and timeout values.");

var repoRoot = FindRepoRoot(AppContext.BaseDirectory);
var workerExe = Path.Combine(repoRoot, "src", "Worker", "bin", "Release", "net10.0", "BachelorProduct.Worker.exe");
if (!File.Exists(workerExe))
    throw new FileNotFoundException("Build the x86 Worker in Release before running Benchmarks.", workerExe);

var workerInfo = new ProcessStartInfo(workerExe)
{
    WorkingDirectory = Path.GetDirectoryName(workerExe)!,
    UseShellExecute = false,
    RedirectStandardOutput = true,
    RedirectStandardError = true,
    CreateNoWindow = true
};
var grpcAddress = configuration["Worker:GrpcAddress"] ?? "http://127.0.0.1:5005";
var webSocketAddress = configuration["Worker:WebSocketAddress"] ?? "ws://127.0.0.1:5006/worker-ws";
var pipeName = configuration["Worker:NamedPipeName"] ?? "bachelorproduct-worker";
workerInfo.ArgumentList.Add("--Worker:BenchmarkingEnabled=true");
workerInfo.ArgumentList.Add($"--Worker:GrpcAddress={grpcAddress}");
workerInfo.ArgumentList.Add($"--Worker:WebSocketAddress={webSocketAddress}");
workerInfo.ArgumentList.Add($"--Worker:NamedPipeName={pipeName}");
workerInfo.Environment["Logging__LogLevel__Default"] = "Warning";
workerInfo.Environment["Logging__LogLevel__Microsoft.AspNetCore"] = "Warning";
const string x86DotNetRoot = @"C:\Program Files (x86)\dotnet";
if (Directory.Exists(x86DotNetRoot))
{
    workerInfo.Environment["DOTNET_ROOT"] = x86DotNetRoot;
    workerInfo.Environment["DOTNET_ROOT_X86"] = x86DotNetRoot;
}
using var worker = Process.Start(workerInfo) ?? throw new InvalidOperationException("Could not start the x86 Worker.");
var workerOutput = new System.Collections.Concurrent.ConcurrentQueue<string>();
worker.OutputDataReceived += (_, e) => { if (e.Data is not null) workerOutput.Enqueue(e.Data); };
worker.ErrorDataReceived += (_, e) => { if (e.Data is not null) workerOutput.Enqueue(e.Data); };
worker.BeginOutputReadLine();
worker.BeginErrorReadLine();

try
{
    await WaitForWorkerAsync(worker, configuration, workerOutput);
    Console.WriteLine($"Worker ready (PID {worker.Id}, x86). Benchmark process x64.");
    Console.WriteLine($"Settings: clients [{string.Join(", ", options.ClientCounts)}], {options.RequestsPerClient} requests/client, " +
                      $"{options.WarmupRequests} warmup requests/scenario, {options.Repetitions} repetitions.");

    var runner = new BenchmarkRunner(options, configuration, worker);
    var repetitions = await runner.RunAsync();
    var aggregates = Aggregate(repetitions);
    var resultsDirectory = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, options.ResultsDirectory));
    var runDirectory = Path.Combine(resultsDirectory, DateTimeOffset.UtcNow.ToString("yyyyMMdd-HHmmss-fff"));
    Directory.CreateDirectory(runDirectory);
    await CsvReporter.WriteAsync(Path.Combine(runDirectory, "repetitions.csv"), repetitions);
    await CsvReporter.WriteAsync(Path.Combine(runDirectory, "aggregated.csv"), aggregates);
    await CsvReporter.WriteLatencySamplesAsync(Path.Combine(runDirectory, "latency-samples.csv"), runner.LatencySamples);
    File.Copy(Path.Combine(AppContext.BaseDirectory, "Reporting", "report.html"),
        Path.Combine(runDirectory, "report.html"), overwrite: true);
    Console.WriteLine($"Results saved to {runDirectory}");
}
finally
{
    if (!worker.HasExited)
    {
        worker.Kill(entireProcessTree: true);
        await worker.WaitForExitAsync();
    }
}

static async Task WaitForWorkerAsync(Process worker, IConfiguration configuration, System.Collections.Concurrent.ConcurrentQueue<string> output)
{
    var address = configuration["Worker:GrpcAddress"] ?? "http://127.0.0.1:5005";
    var webSocketAddress = new Uri(configuration["Worker:WebSocketAddress"] ?? "ws://127.0.0.1:5006/worker-ws");
    var deadline = Stopwatch.StartNew();
    while (deadline.Elapsed < TimeSpan.FromSeconds(45) && !worker.HasExited)
    {
        var workerReportedWebSocketReady = output.Any(line =>
            line.Contains($"Worker WebSocket ready at {webSocketAddress}", StringComparison.OrdinalIgnoreCase));
        if (!workerReportedWebSocketReady)
        {
            await Task.Delay(100);
            continue;
        }
        try
        {
            using var channel = GrpcChannel.ForAddress(address);
            var client = new BachelorProduct.Contracts.V1.Worker.WorkerClient(channel);
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(2));
            var ready = await client.BenchmarkEchoAsync(new BachelorProduct.Contracts.V1.EmptyRequest(), cancellationToken: timeout.Token);
            if (ready.Cars.Count != 3)
                throw new InvalidDataException("Worker benchmark operation returned unexpected readiness data.");
            using var tcp = new System.Net.Sockets.TcpClient();
            await tcp.ConnectAsync(webSocketAddress.Host, webSocketAddress.Port, timeout.Token);
            return;
        }
        catch (Exception exception)
        {
            if (worker.HasExited)
                throw new InvalidOperationException($"Worker exited during startup: {string.Join(Environment.NewLine, output)}", exception);
            await Task.Delay(150);
        }
    }
    throw new InvalidOperationException(worker.HasExited
        ? $"Worker exited during startup: {string.Join(Environment.NewLine, output)}"
        : $"Worker did not report both listeners ready at {address} and {webSocketAddress} within 45 seconds. " +
          string.Join(Environment.NewLine, output));
}

static string FindRepoRoot(string start)
{
    var directory = new DirectoryInfo(start);
    while (directory is not null)
    {
        if (Directory.Exists(Path.Combine(directory.FullName, "src")) && Directory.Exists(Path.Combine(directory.FullName, "solutions")))
            return directory.FullName;
        directory = directory.Parent;
    }
    throw new DirectoryNotFoundException("Could not locate repository root from benchmark output directory.");
}

static List<BenchmarkResult> Aggregate(IEnumerable<BenchmarkResult> repetitions) => repetitions
    .GroupBy(r => new { r.Mechanism, r.Operation, r.BenchmarkType, r.ConnectionStrategy, r.ConcurrentClients })
    .Select(group =>
    {
        var rows = group.ToArray();
        double Avg(Func<BenchmarkResult, double> selector) => rows.Average(selector);
        var total = rows.Sum(r => r.TotalRequests);
        var success = rows.Sum(r => r.SuccessfulRequests);
        var failed = rows.Sum(r => r.FailedRequests);
        return new BenchmarkResult
        {
            Timestamp = DateTimeOffset.UtcNow, Mechanism = group.Key.Mechanism, Operation = group.Key.Operation,
            BenchmarkType = group.Key.BenchmarkType, ConnectionStrategy = group.Key.ConnectionStrategy,
            Repetition = 0, ConcurrentClients = group.Key.ConcurrentClients, TotalRequests = total,
            SuccessfulRequests = success, FailedRequests = failed, Timeouts = rows.Sum(r => r.Timeouts),
            ErrorRate = total == 0 ? 0 : (double)failed / total,
            MeanLatencyMs = Avg(r => r.MeanLatencyMs), MedianLatencyMs = Avg(r => r.MedianLatencyMs),
            P95LatencyMs = Avg(r => r.P95LatencyMs), P99LatencyMs = Avg(r => r.P99LatencyMs),
            MinimumLatencyMs = rows.Min(r => r.MinimumLatencyMs), MaximumLatencyMs = rows.Max(r => r.MaximumLatencyMs),
            StandardDeviationMs = Avg(r => r.StandardDeviationMs),
            ThroughputRequestsPerSecond = Avg(r => r.ThroughputRequestsPerSecond),
            BenchmarkAverageCpuPercent = Avg(r => r.BenchmarkAverageCpuPercent), BenchmarkPeakCpuPercent = rows.Max(r => r.BenchmarkPeakCpuPercent),
            WorkerAverageCpuPercent = Avg(r => r.WorkerAverageCpuPercent), WorkerPeakCpuPercent = rows.Max(r => r.WorkerPeakCpuPercent),
            BenchmarkAverageWorkingSetMb = Avg(r => r.BenchmarkAverageWorkingSetMb), BenchmarkPeakWorkingSetMb = rows.Max(r => r.BenchmarkPeakWorkingSetMb),
            WorkerAverageWorkingSetMb = Avg(r => r.WorkerAverageWorkingSetMb), WorkerPeakWorkingSetMb = rows.Max(r => r.WorkerPeakWorkingSetMb),
            TotalExecutionTimeSeconds = Avg(r => r.TotalExecutionTimeSeconds)
        };
    }).ToList();
