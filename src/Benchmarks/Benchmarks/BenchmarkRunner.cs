using System.Diagnostics;
using BachelorProduct.Api.Services;
using BachelorProduct.Benchmarks.Models;
using BachelorProduct.Contracts.V1;
using Microsoft.Extensions.Configuration;

namespace BachelorProduct.Benchmarks.Benchmarks;

internal sealed class BenchmarkRunner(BenchmarkConfiguration options, IConfiguration configuration, Process worker)
{
    private readonly Dictionary<string, string> _expected = new(StringComparer.Ordinal);
    private readonly TimeSpan _timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
    private readonly System.Collections.Concurrent.ConcurrentBag<LatencySample> _latencySamples = [];
    public IReadOnlyCollection<LatencySample> LatencySamples => _latencySamples.ToArray();

    public async Task<List<BenchmarkResult>> RunAsync()
    {
        using var channel = Grpc.Net.Client.GrpcChannel.ForAddress(configuration["Worker:GrpcAddress"]!);
        var clients = new (string Name, IWorkerClient Client)[]
        {
            ("NamedPipes", new NamedPipeWorkerClient(configuration)),
            ("gRPC", new WorkerGrpcClient(new Worker.WorkerClient(channel))),
            ("WebSockets", new WebSocketWorkerClient(configuration))
        };
        var operations = new[] { "GetItems", "Login", "BenchmarkEcho" };
        var output = new List<BenchmarkResult>();

        foreach (var operation in operations)
        foreach (var clientsCount in options.ClientCounts)
        for (var repetition = 1; repetition <= options.Repetitions; repetition++)
        {
            var ordered = repetition % 2 == 0 ? clients.Reverse().ToArray() : clients;
            foreach (var mechanism in ordered)
            {
                await WarmupAsync(mechanism.Client, operation, clientsCount);
                var result = await MeasureAsync(mechanism.Name, mechanism.Client, operation, clientsCount, repetition);
                output.Add(result);
                Reporting.ConsoleReporter.Print(result);
            }
        }
        return output;
    }

    private async Task WarmupAsync(IWorkerClient client, string operation, int clientCount)
    {
        var tasks = Enumerable.Range(0, clientCount).Select(async clientIndex =>
        {
            var requestsForClient = options.WarmupRequests / clientCount +
                (clientIndex < options.WarmupRequests % clientCount ? 1 : 0);
            for (var i = 0; i < requestsForClient; i++)
            {
                using var timeout = new CancellationTokenSource(_timeout);
                try
                {
                    var signature = await InvokeAsync(client, operation, timeout.Token);
                    Validate(operation, signature);
                }
                catch (Exception exception)
                {
                    throw new InvalidOperationException(
                        $"Warmup failed for {operation} over {client.GetType().Name} at {clientCount} client(s). " +
                        "No benchmark results were recorded. On Windows, repeated per-request WebSocket connections can exhaust ephemeral ports; " +
                        "wait for old connections to expire or reduce requests/repetitions while diagnosing. " +
                        $"Cause: {exception.Message}", exception);
                }
            }
        });
        await Task.WhenAll(tasks);
    }

    private async Task<BenchmarkResult> MeasureAsync(string mechanism, IWorkerClient client, string operation, int clientCount, int repetition)
    {
        var total = (long)clientCount * options.RequestsPerClient;
        var latencies = new System.Collections.Concurrent.ConcurrentBag<double>();
        var samples = new System.Collections.Concurrent.ConcurrentBag<LatencySample>();
        long success = 0, failed = 0, timeouts = 0;
        var sampler = new ResourceSampler(Process.GetCurrentProcess(), worker);
        var stopwatch = Stopwatch.StartNew();
        using var samplingCancellation = new CancellationTokenSource();
        var sampling = sampler.SampleAsync(samplingCancellation.Token);
        var tasks = Enumerable.Range(0, clientCount).Select(async clientIndex =>
        {
            for (var i = 0; i < options.RequestsPerClient; i++)
            {
                using var requestTimeout = new CancellationTokenSource(_timeout);
                var requestTimer = Stopwatch.StartNew();
                var succeeded = false;
                try
                {
                    var signature = await InvokeAsync(client, operation, requestTimeout.Token);
                    requestTimer.Stop();
                    Validate(operation, signature);
                    succeeded = true;
                    Interlocked.Increment(ref success);
                }
                catch (OperationCanceledException) when (requestTimeout.IsCancellationRequested)
                {
                    Interlocked.Increment(ref failed);
                    Interlocked.Increment(ref timeouts);
                }
                catch (Grpc.Core.RpcException exception) when (exception.StatusCode == Grpc.Core.StatusCode.DeadlineExceeded)
                {
                    Interlocked.Increment(ref failed);
                    Interlocked.Increment(ref timeouts);
                }
                catch (TimeoutException)
                {
                    Interlocked.Increment(ref failed);
                    Interlocked.Increment(ref timeouts);
                }
                catch
                {
                    Interlocked.Increment(ref failed);
                }
                finally
                {
                    if (requestTimer.IsRunning) requestTimer.Stop();
                    latencies.Add(requestTimer.Elapsed.TotalMilliseconds);
                    samples.Add(new LatencySample
                    {
                        Timestamp = DateTimeOffset.UtcNow,
                        Mechanism = mechanism,
                        Operation = operation,
                        ConnectionStrategy = mechanism == "gRPC" ? "PersistentChannel" : "NewConnectionPerOperation",
                        Repetition = repetition,
                        ConcurrentClients = clientCount,
                        RequestNumber = clientIndex * options.RequestsPerClient + i + 1,
                        Succeeded = succeeded,
                        LatencyMs = requestTimer.Elapsed.TotalMilliseconds
                    });
                }
            }
        });
        await Task.WhenAll(tasks);
        foreach (var sample in samples) _latencySamples.Add(sample);
        stopwatch.Stop();
        samplingCancellation.Cancel();
        await sampling;
        var sorted = latencies.Order().ToArray();
        var mean = sorted.Length == 0 ? 0 : sorted.Average();
        var variance = sorted.Length == 0 ? 0 : sorted.Average(value => Math.Pow(value - mean, 2));
        return new BenchmarkResult
        {
            Timestamp = DateTimeOffset.UtcNow, Mechanism = mechanism, Operation = operation,
            BenchmarkType = operation == "BenchmarkEcho" ? "IsolatedCommunication" : "NativeOperation",
            ConnectionStrategy = mechanism == "gRPC" ? "PersistentChannel" : "NewConnectionPerOperation",
            Repetition = repetition, ConcurrentClients = clientCount, TotalRequests = total,
            SuccessfulRequests = success, FailedRequests = failed, Timeouts = timeouts,
            ErrorRate = total == 0 ? 0 : (double)failed / total,
            MeanLatencyMs = mean, MedianLatencyMs = Percentile(sorted, .50), P95LatencyMs = Percentile(sorted, .95),
            P99LatencyMs = Percentile(sorted, .99), MinimumLatencyMs = sorted.FirstOrDefault(),
            MaximumLatencyMs = sorted.LastOrDefault(), StandardDeviationMs = Math.Sqrt(variance),
            ThroughputRequestsPerSecond = stopwatch.Elapsed.TotalSeconds == 0 ? 0 : success / stopwatch.Elapsed.TotalSeconds,
            BenchmarkAverageCpuPercent = sampler.BenchmarkAverageCpu, BenchmarkPeakCpuPercent = sampler.BenchmarkPeakCpu,
            WorkerAverageCpuPercent = sampler.WorkerAverageCpu, WorkerPeakCpuPercent = sampler.WorkerPeakCpu,
            BenchmarkAverageWorkingSetMb = sampler.BenchmarkAverageMemory, BenchmarkPeakWorkingSetMb = sampler.BenchmarkPeakMemory,
            WorkerAverageWorkingSetMb = sampler.WorkerAverageMemory, WorkerPeakWorkingSetMb = sampler.WorkerPeakMemory,
            TotalExecutionTimeSeconds = stopwatch.Elapsed.TotalSeconds
        };
    }

    private async Task<string> InvokeAsync(IWorkerClient client, string operation, CancellationToken cancellationToken)
    {
        return operation switch
        {
            "GetItems" => ItemsSignature(await client.GetItemsAsync(cancellationToken)),
            "Login" => LoginSignature(await client.LoginAsync(options.LoginUsername, options.LoginPassword, cancellationToken)),
            "BenchmarkEcho" => ItemsSignature(await client.BenchmarkEchoAsync(cancellationToken)),
            _ => throw new InvalidOperationException($"Unknown operation {operation}")
        };
    }

    private void Validate(string operation, string signature)
    {
        string? expected;
        lock (_expected)
        {
            if (!_expected.TryGetValue(operation, out expected)) _expected[operation] = expected = signature;
        }
        if (!string.Equals(expected, signature, StringComparison.Ordinal))
            throw new InvalidDataException($"{operation} returned a result that differs from the first validated response.");
        if (operation == "Login" && !signature.StartsWith("True|", StringComparison.Ordinal))
            throw new InvalidDataException("Configured benchmark credentials did not authenticate successfully.");
        if (operation != "Login" && signature.Length == 0)
            throw new InvalidDataException($"{operation} returned no items.");
    }

    private static string ItemsSignature(GetItemsReply reply) => string.Join(";", reply.Cars.Select(car =>
        $"{car.Id}|{car.Manufacturer}|{car.Name}|{car.Price}|{car.Year}"));
    private static string LoginSignature(LoginReply reply) => $"{reply.Authenticated}|{reply.UserId}|{reply.Email}";
    private static double Percentile(double[] sorted, double percentile) => sorted.Length == 0 ? 0 : sorted[(int)Math.Ceiling(percentile * sorted.Length) - 1];
}

internal sealed class ResourceSampler(Process benchmark, Process worker)
{
    private readonly List<double> _benchmarkCpu = [], _workerCpu = [], _benchmarkMemory = [], _workerMemory = [];
    public double BenchmarkAverageCpu => _benchmarkCpu.DefaultIfEmpty().Average();
    public double WorkerAverageCpu => _workerCpu.DefaultIfEmpty().Average();
    public double BenchmarkPeakCpu => _benchmarkCpu.DefaultIfEmpty().Max();
    public double WorkerPeakCpu => _workerCpu.DefaultIfEmpty().Max();
    public double BenchmarkAverageMemory => _benchmarkMemory.DefaultIfEmpty().Average();
    public double WorkerAverageMemory => _workerMemory.DefaultIfEmpty().Average();
    public double BenchmarkPeakMemory => _benchmarkMemory.DefaultIfEmpty().Max();
    public double WorkerPeakMemory => _workerMemory.DefaultIfEmpty().Max();

    public async Task SampleAsync(CancellationToken cancellationToken)
    {
        var priorBenchmarkCpu = benchmark.TotalProcessorTime;
        var priorWorkerCpu = worker.TotalProcessorTime;
        var prior = Stopwatch.StartNew();
        while (!cancellationToken.IsCancellationRequested)
        {
            benchmark.Refresh(); worker.Refresh();
            var elapsed = prior.Elapsed.TotalSeconds;
            if (elapsed <= 0) continue;
            var currentBenchmarkCpu = benchmark.TotalProcessorTime;
            var currentWorkerCpu = worker.TotalProcessorTime;
            _benchmarkCpu.Add(Math.Max(0, (currentBenchmarkCpu - priorBenchmarkCpu).TotalSeconds / elapsed * 100 / Environment.ProcessorCount));
            _workerCpu.Add(Math.Max(0, (currentWorkerCpu - priorWorkerCpu).TotalSeconds / elapsed * 100 / Environment.ProcessorCount));
            _benchmarkMemory.Add(benchmark.WorkingSet64 / 1024d / 1024d);
            _workerMemory.Add(worker.WorkingSet64 / 1024d / 1024d);
            priorBenchmarkCpu = currentBenchmarkCpu; priorWorkerCpu = currentWorkerCpu; prior.Restart();
            await Task.Delay(100, cancellationToken).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }
    }
}
