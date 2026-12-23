# Worker integration tests


These tests send requests to the real Worker process over gRPC, named pipes, and WebSockets. The test fixtures start and stop the Worker automatically; you do not need to start it in a separate terminal.


## Requirements


- Windows, because the Worker uses Windows named pipes and the x86 native library.
- The .NET 10 SDK with x86 support.
- `Natives\build32\fakedll.dll`, which the test project copies to its output.


The Worker must run as an x86 process to load `fakedll.dll`. The fixtures reuse the Debug x86 build with `dotnet run --arch x86 --no-build`, assign unique loopback ports and a unique named-pipe name, and wait for it to start.


## Run the tests


From the repository root, build the x86 Worker before running any of the integration tests:


```powershell
dotnet build .\src\Worker\BachelorProduct.Worker.csproj --configuration Debug --arch x86
```


Run the full test project:


```powershell
dotnet test .\Tests\Tests.Worker\Tests.Worker.csproj --configuration Debug
```


To run a specific integration-test class, add a fully qualified name filter:


```powershell
dotnet test .\Tests\Tests.Worker\Tests.Worker.csproj `
  --filter "FullyQualifiedName~Tests.Worker.IntegrationTests.GrpcTests"


dotnet test .\Tests\Tests.Worker\Tests.Worker.csproj `
  --filter "FullyQualifiedName~Tests.Worker.IntegrationTests.NamedPipesTests"


dotnet test .\Tests\Tests.Worker\Tests.Worker.csproj `
  --filter "FullyQualifiedName~Tests.Worker.IntegrationTests.WebSocketTests"
```


Run the benchmark integration tests with:


```powershell
dotnet test .\Tests\Tests.Worker\Tests.Worker.csproj `
  --filter "FullyQualifiedName~Tests.Worker.IntegrationTests.BenchmarkTests"
```


## Test fixtures


- `WorkerFixture` starts one Worker with the normal configuration. The gRPC, named-pipe, and WebSocket test classes share it through an xUnit collection fixture. It exposes the gRPC address, named-pipe name, and WebSocket address.
- Benchmark tests use separate Worker instances because `Worker:BenchmarkingEnabled` is set at startup. One instance has benchmarking enabled and the other disabled; the gRPC, named-pipe, and WebSocket benchmark tests share those instances.


## Benchmark tests


Benchmark tests are kept in separate files so they can be selected independently from the regular integration tests. They verify `BenchmarkEcho` with benchmarking both enabled and disabled. Because the setting is read when the Worker starts, the tests use separate `WorkerFixture` instances for the two configurations and send requests over the real gRPC, named-pipe, and WebSocket transports. The fixtures start and stop those Worker processes; no manual startup or in-process Kestrel host is needed.


## Coverage


- **gRPC:** login with valid, incorrect, and empty credentials; `GetCars` and `GetUsers`; benchmark echo enabled and disabled.
- **Named pipes:** login, `GetCars`, `GetUsers`, unknown operations, and benchmark echo enabled and disabled.
- **WebSockets:** login with valid, incorrect, and empty credentials; `GetCars` and `GetUsers`; unknown operations; benchmark echo enabled and disabled.


The integration workflows install the x86 .NET SDK, build the x86 Worker once, and run their selected test classes. No separate Worker-start step is needed because the fixtures manage the process lifecycle.

