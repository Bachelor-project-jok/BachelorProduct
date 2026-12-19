# IPC Performance Benchmarks

This console application measures requests from an x64 process to the existing x86 Worker over Named Pipes, gRPC, and WebSockets. It benchmarks `GetItems` and `Login` through their normal Worker handlers, plus the opt-in `BenchmarkEcho` operation, which returns three fixed car records without accessing the native DLL or a database.

## Build and run

Use .NET 10 SDK x64 and the .NET 10 x86 runtime. Close any separately running Worker first because this runner starts its own Worker and uses the configured local ports and pipe name.

```powershell
dotnet build .\src\Worker\BachelorProduct.Worker.csproj -c Release -p:PlatformTarget=x86
dotnet build .\src\Benchmarks\BachelorProduct.Benchmarks.csproj -c Release -p:PlatformTarget=x64
dotnet run --project .\src\Benchmarks\BachelorProduct.Benchmarks.csproj -c Release --no-build
```

The runner checks that it is x64, starts the Worker from its Release output, enables the benchmark-only operation through a process argument, waits for gRPC readiness, then shuts down the Worker when the run finishes. Benchmark requests go directly to Worker clients and do not pass through the HTTP API. The Worker setting `Worker:BenchmarkingEnabled` defaults to false; only the runner sets it to true.

## Configuration

Edit `appsettings.json` or override settings through standard .NET configuration environment variables (for example `Benchmark__RequestsPerClient=200`). Options are `ClientCounts` (default 1, 5, 10), `RequestsPerClient` (1,000), `WarmupRequests` (100 total per scenario and transport, distributed across its clients), `Repetitions` (5), `TimeoutSeconds` (10), `LoginUsername` and `LoginPassword` (default native test credentials `user1` / `password1`), `ResultsDirectory`, and the `Worker` endpoint, pipe name, and `ConnectTimeoutMs` settings. Each simulated client sends one request at a time; clients within a scenario run concurrently. Set `Worker:ConnectTimeoutMs` to the same value as `TimeoutSeconds` when changing the request timeout.

The run alternates transport order on odd and even repetitions. It warms each transport, operation, and concurrency scenario before recording that scenario. Warmup requests are excluded from all measured values. Requests that fail validation or throw are recorded as failures; timeout cancellations are also counted as timeouts. Requests are never retried.

## Scenarios and connection behavior

Each transport runs `GetItems`, `Login`, and the isolated `BenchmarkEcho` for each configured client count and repetition. Native operations use the same credentials and dispatch to the same DLL-backed Worker methods. `BenchmarkEcho` returns equivalent fixed data for all transports and is tagged `IsolatedCommunication`; DLL-backed results are tagged `NativeOperation`.

Named Pipe and WebSocket clients create a connection per operation. gRPC reuses one channel for the run, matching the API client’s channel behavior. The current Worker implementations accept only one request per Named Pipe or WebSocket connection, and those clients close after each request. A persistent Named Pipe/WebSocket comparison is not included because it requires a different request lifecycle/protocol on both Worker and client sides; enabling it would measure changed Worker behavior rather than the existing implementations. Persistent gRPC channel results are reported as such.

Named Pipe server dispatch is sequential: it finishes one connection before accepting the next. gRPC and WebSocket handlers are hosted through Kestrel and can serve concurrent requests. Native DLL thread safety is not established by the repository, so interpret concurrent `GetItems` and `Login` measurements cautiously. `BenchmarkEcho` isolates transport and serialization behavior without native calls. The benchmark does not change any transport’s serialization format.

Serialization differs by transport: gRPC uses protobuf over HTTP/2; Named Pipes use line-delimited JSON over a byte-mode pipe; WebSockets use JSON text frames over WebSocket/HTTP/1. This benchmark includes connection setup in every Named Pipe and WebSocket operation, but not gRPC channel setup after its initial warmup/connection.

## Metrics and output

Each repetition records request latency in milliseconds (mean, min, max, median/P50, P95, P99, population standard deviation), successful-request throughput over the whole scenario, total/success/failure/timeout counts and error rate. CPU is sampled at approximately 100 ms intervals and normalized to machine logical processor count. Working set and CPU are recorded for both the benchmark and Worker processes, with average and sampled peak values. Very short scenarios can have sparse resource samples.

The console prints a compact line per repetition. Three CSV files are written under a new UTC timestamp directory beneath `ResultsDirectory`: `repetitions.csv` contains each run, `aggregated.csv` contains groups averaged across repetitions (repetition number 0), and `latency-samples.csv` contains each measured request's latency and success status. Existing result directories are not overwritten. Each run also includes `report.html`, a local browser view for summary metrics and a cumulative latency distribution. The report averages repetition-level summary metrics and combines their successful request samples for the distribution. Open it and select that run's `repetitions.csv` and `latency-samples.csv`; it does not upload data or require a web server. The same viewer is available at `src/Benchmarks/Reporting/report.html` for earlier result folders, though existing folders without `latency-samples.csv` cannot show a request-level distribution.

## Reproducibility and limitations

Run on the same machine, with Release builds, no attached debugger, x64 Benchmarks, and x86 Worker. Keep background load low and use the same configuration for comparisons. The runner validates that each transport returns the same serialized result signature for each operation; the Login credential must authenticate successfully. Startup readiness invokes `GetItems` once before benchmark warmup, and that startup request is not measured. Initial gRPC channel establishment is consequently outside recorded request latency.

Resource sampling is process-level, not per-operation attribution. CPU averages are interval samples, and peak values are the largest sampled values. Aggregated percentile and standard deviation columns are arithmetic means of per-repetition statistics, not statistics recomputed from all raw request samples. The native DLL may have its own global state, and its thread-safety behavior is outside the managed code’s guarantees. The current Named Pipe service serializes accepts, so its higher-concurrency results include server queueing. No HTTP API routing, database work, or large-scale load is part of these tests.
