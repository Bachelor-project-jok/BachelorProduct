using BachelorProduct.Worker.Natives;
using BachelorProduct.Worker.Services;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using System.Diagnostics;
using System.Net;

if (Environment.Is64BitProcess || IntPtr.Size != 4)
{
    throw new PlatformNotSupportedException(
        "BachelorProduct.Worker must run as a 32-bit x86 process.");
}

var builder = WebApplication.CreateBuilder(args);
var grpcAddress = builder.Configuration["Worker:GrpcAddress"] ?? "http://127.0.0.1:5005";
if (!Uri.TryCreate(grpcAddress, UriKind.Absolute, out var grpcUri)
    || grpcUri.Scheme != Uri.UriSchemeHttp
    || !grpcUri.IsLoopback
    || grpcUri.Port < 1)
{
    throw new InvalidOperationException(
        "Worker:GrpcAddress must be an HTTP loopback address with an explicit port, such as http://127.0.0.1:5005.");
}

var webSocketAddress = builder.Configuration["Worker:WebSocketAddress"]
    ?? "ws://127.0.0.1:5006/worker-ws";
if (!Uri.TryCreate(webSocketAddress, UriKind.Absolute, out var webSocketUri)
    || webSocketUri.Scheme != "ws"
    || !webSocketUri.IsLoopback
    || webSocketUri.Port < 1
    || webSocketUri.AbsolutePath != "/worker-ws")
{
    throw new InvalidOperationException(
        "Worker:WebSocketAddress must be a ws loopback address with an explicit port and /worker-ws path, such as ws://127.0.0.1:5006/worker-ws.");
}

var listenAddress = IPAddress.TryParse(grpcUri.Host, out var parsedAddress)
    ? parsedAddress
    : IPAddress.Loopback;

builder.WebHost.ConfigureKestrel(options =>
{
    options.Listen(listenAddress, grpcUri.Port, listenOptions =>
    {
        listenOptions.Protocols = HttpProtocols.Http2;
    });
    options.Listen(listenAddress, webSocketUri.Port, listenOptions =>
    {
        listenOptions.Protocols = HttpProtocols.Http1;
    });
});

builder.Services.AddSingleton<IFakedllNative, FakedllNative>();
builder.Services.AddSingleton<IFakedllService, FakedllService>();
builder.Services.AddHostedService<NamedPipeWorkerService>();
builder.Services.AddSingleton<WebSocketWorkerService>();
// Add services to the container.
builder.Services.AddGrpc();
builder.Services.AddGrpcReflection();

var app = builder.Build();

app.UseWebSockets();
app.Map("/worker-ws", (HttpContext context, WebSocketWorkerService service) => service.HandleAsync(context));
app.MapGrpcService<GrpcWorkerService>();
app.MapGrpcReflectionService();

// Report the configured address so the API can be pointed at this worker.
app.Lifetime.ApplicationStarted.Register(() =>
{
    Console.WriteLine($"Worker ready at {grpcAddress}");
    Console.WriteLine($"Worker WebSocket ready at {webSocketAddress}");
    Console.Out.Flush();
});

var apiProcessId = builder.Configuration.GetValue<int?>("Worker:ApiProcessId");
if (apiProcessId is not null)
{
    var apiProcess = Process.GetProcessById(apiProcessId.Value);
    _ = Task.Run(async () =>
    {
        await apiProcess.WaitForExitAsync();
        Environment.Exit(0);
    });
}

app.Run();
