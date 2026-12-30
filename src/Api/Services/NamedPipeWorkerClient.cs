using System.IO.Pipes;
using System.Text;
using System.Text.Json;
using BachelorProduct.Contracts.NamedPipes;
using BachelorProduct.Contracts.V1;

namespace BachelorProduct.Api.Services;

public sealed class NamedPipeWorkerClient(IConfiguration configuration) : IWorkerClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly string _pipeName = configuration["Worker:NamedPipeName"] ?? "bachelorproduct-worker";
    private readonly int _connectTimeoutMs = configuration.GetValue("Worker:ConnectTimeoutMs", 5_000);

    public async Task<GetCarsReply> GetCarsAsync(CancellationToken cancellationToken = default)
    {
        var response = await SendAsync(new WorkerPipeRequest { Operation = "GetCars" }, cancellationToken);
        var reply = new GetCarsReply();
        reply.Cars.AddRange(response.Cars.Select(item => new Car
        {
            Id = item.Id,
            Manufacturer = item.Manufacturer,
            Name = item.Name,
            Price = item.Price,
            Year = item.Year
        }));
        return reply;
    }

    public async Task<GetUsersReply> GetUsersAsync(CancellationToken cancellationToken = default)
    {
        var response = await SendAsync(new WorkerPipeRequest { Operation = "GetUsers" }, cancellationToken);
        var reply = new GetUsersReply();
        reply.Users.AddRange(response.Users.Select(user => new User
        {
            Id = user.Id,
            Username = user.Username,
            Email = user.Email
        }));
        return reply;
    }

    public async Task<LoginReply> LoginAsync(
        string username,
        string password,
        CancellationToken cancellationToken = default)
    {
        var response = await SendAsync(new WorkerPipeRequest
        {
            Operation = "Login",
            Username = username,
            Password = password
        }, cancellationToken);

        return new LoginReply
        {
            Authenticated = response.Authenticated,
            UserId = response.UserId,
            Email = response.Email,
            Role = response.Role
        };
    }

    public async Task<GetCarsReply> BenchmarkEchoAsync(CancellationToken cancellationToken = default)
    {
        var response = await SendAsync(new WorkerPipeRequest { Operation = "BenchmarkEcho" }, cancellationToken);
        var reply = new GetCarsReply();
        reply.Cars.AddRange(response.Cars.Select(item => new Car
        {
            Id = item.Id, Manufacturer = item.Manufacturer, Name = item.Name, Price = item.Price, Year = item.Year
        }));
        return reply;
    }

    private async Task<WorkerPipeResponse> SendAsync(
        WorkerPipeRequest request,
        CancellationToken cancellationToken)
    {
        await using var pipe = new NamedPipeClientStream(
            ".", _pipeName, PipeDirection.InOut, PipeOptions.Asynchronous);
        await pipe.ConnectAsync(_connectTimeoutMs, cancellationToken);

        using var reader = new StreamReader(pipe, Encoding.UTF8, leaveOpen: true);
        await using var writer = new StreamWriter(pipe, new UTF8Encoding(false), leaveOpen: true);

        await writer.WriteLineAsync(JsonSerializer.Serialize(request, JsonOptions));
        await writer.FlushAsync(cancellationToken);

        var json = await reader.ReadLineAsync(cancellationToken);
        if (json is null)
        {
            throw new IOException("The worker closed the named pipe without returning a response.");
        }

        var response = JsonSerializer.Deserialize<WorkerPipeResponse>(json, JsonOptions)
            ?? throw new InvalidDataException("The worker returned an empty named-pipe response.");
        if (!response.Success)
        {
            throw new InvalidOperationException(response.Error ?? "The named-pipe worker request failed.");
        }

        return response;
    }
}
