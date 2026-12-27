# Comparing gRPC, named pipes, and WebSockets

The worker hosts all three transports at the same time. The gRPC service and protobuf contract are unchanged. Named pipes and WebSockets dispatch the same `GetCars` and `Login` operations to the same `IFakedllService`, so the native DLL and business logic are shared. `WorkerHost` (at startup) and `AuthenticationsController` use `IWorkerClient`. Choose its implementation by setting `Worker:Transport` in `src/Api/appsettings.json` to `gRPC`, `NamedPipes` or `WebSockets`, then restart the API. The value is case-sensitive.

## Run the API and worker

Start the Worker project and then the API project. The worker hosts gRPC at `http://127.0.0.1:5005`, WebSockets at `ws://127.0.0.1:5006/worker-ws`, and the named-pipe server at `bachelorproduct-worker` by default. The API settings must match the worker settings; addresses and pipe names are configurable under `Worker` in their respective appsettings files. Both network listeners are restricted to loopback. The WebSocket endpoint uses one JSON text request and one JSON text response per connection.

The API controller keeps the same routes regardless of the selected worker transport:

| Operation | API route |
| --- | --- |
| List items | `GET /api/DynamicLinkLibraries/cars` |
| Login | `POST /api/v1/authentications/tokens` |

All API operations use the registered `IWorkerClient` implementation. The routes accept the same request and return the same response shapes for each worker transport.

The login route accepts a JSON body with `username` and `password`. Each selected transport returns the same API response shape.

## Call through named pipes

The Contracts project contains a client that returns the same protobuf reply types as the gRPC client. From another .NET project referencing Contracts:

```csharp
using BachelorProduct.Contracts.NamedPipes;

var client = new NamedPipeWorkerClient();
var cars = await client.GetCarsAsync();
var login = await client.LoginAsync("username", "password");
```

Pass a `CancellationToken` to either method to cancel connection or request I/O. Calls use a new local pipe connection and a newline-delimited JSON request/response. The worker currently handles one pipe request at a time.

## What to compare

Run the same calls repeatedly through the generated gRPC client and `NamedPipeWorkerClient`, keeping payloads and worker state the same. Compare end-to-end latency and throughput separately, and include warm-up runs. gRPC uses HTTP/2 with protobuf serialization; the pipe implementation uses local Windows IPC with JSON serialization. This is a transport comparison, not a change to the worker's business logic.
