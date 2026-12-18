using BachelorProduct.Worker.Services;
using Microsoft.AspNetCore.Server.Kestrel.Core;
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

var listenAddress = IPAddress.TryParse(grpcUri.Host, out var parsedAddress)
    ? parsedAddress
    : IPAddress.Loopback;

builder.WebHost.ConfigureKestrel(options =>
{
    options.Listen(listenAddress, grpcUri.Port, listenOptions =>
    {
        listenOptions.Protocols = HttpProtocols.Http2;
    });
});

builder.Services.AddSingleton<IFakedllService, FakedllService>();
builder.Services.AddHostedService<NamedPipeWorkerService>();
// Add services to the container.
builder.Services.AddGrpc();
builder.Services.AddGrpcReflection();

var app = builder.Build();

app.MapGrpcService<GrpcWorkerService>();
app.MapGrpcReflectionService();

// Report the configured address so the API can be pointed at this worker.
app.Lifetime.ApplicationStarted.Register(() =>
{
    Console.WriteLine($"Worker ready at {grpcAddress}");
    Console.Out.Flush();
});
app.Run();
