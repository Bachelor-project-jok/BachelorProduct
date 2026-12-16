using BachelorProduct.Worker.Services;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using System.Net;

if (Environment.Is64BitProcess || IntPtr.Size != 4)
{
    throw new PlatformNotSupportedException(
        "BachelorProduct.Worker must run as a 32-bit x86 process.");
}

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(options =>
{
    // Listen on a dynamic port for gRPC on localhost API decides port
    options.Listen(IPAddress.Loopback, 0, listenOptions =>
    {
        listenOptions.Protocols = HttpProtocols.Http2;
    });
});

builder.Services.AddSingleton<IFakedllService, FakedllService>();
// Add services to the container.
builder.Services.AddGrpc();
builder.Services.AddGrpcReflection();

var app = builder.Build();

app.MapGrpcService<WorkerService>();
app.MapGrpcReflectionService();

// After Kestral starts, report the dynamic address to parent API
app.Lifetime.ApplicationStarted.Register(() =>
{
    var server = app.Services.GetRequiredService<IServer>();
    var addresses = server.Features.Get<IServerAddressesFeature>()?.Addresses;
    var address = addresses?.SingleOrDefault();
    if ( string.IsNullOrEmpty(address))
    {
        throw new InvalidOperationException("Failed to get the server address.");
    }
    Console.WriteLine($"Worker ready at {address}");
    Console.Out.Flush();
});
app.Run();
