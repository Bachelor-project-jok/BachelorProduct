# Comparing gRPC and named pipes

The worker now hosts both transports at the same time. The existing gRPC service and protobuf contract are unchanged. The named-pipe transport dispatches the same `GetItems` and `Login` operations to the same `IFakedllService`, so the native DLL and business logic are shared.

## Run the API and worker

Start the Worker project and then the API project. The worker hosts gRPC at `http://127.0.0.1:5005` and the named-pipe server at `bachelorproduct-worker` by default. The API settings must match the worker settings; both addresses/names are configurable under `Worker` in their respective appsettings files. The gRPC listener is restricted to loopback.

The API exposes matching route groups so the transports can be compared through the same HTTP interface:

| Operation | gRPC | Named pipes |
| --- | --- | --- |
| List items | `GET /api/grpc/items` | `GET /api/named-pipes/items` |
| Login | `POST /api/grpc/login` | `POST /api/named-pipes/login` |

Both login routes accept a JSON body with `username` and `password`. They return equivalent API response shapes. If the worker is unavailable, the gRPC routes return HTTP 503.

## Call through named pipes

The Contracts project contains a client that returns the same protobuf reply types as the gRPC client. From another .NET project referencing Contracts:

```csharp
using BachelorProduct.Contracts.NamedPipes;

var client = new NamedPipeWorkerClient();
var items = await client.GetItemsAsync();
var login = await client.LoginAsync("username", "password");
```

Pass a `CancellationToken` to either method to cancel connection or request I/O. Calls use a new local pipe connection and a newline-delimited JSON request/response. The worker currently handles one pipe request at a time.

## What to compare

Run the same calls repeatedly through the generated gRPC client and `NamedPipeWorkerClient`, keeping payloads and worker state the same. Compare end-to-end latency and throughput separately, and include warm-up runs. gRPC uses HTTP/2 with protobuf serialization; the pipe implementation uses local Windows IPC with JSON serialization. This is a transport comparison, not a change to the worker's business logic.
