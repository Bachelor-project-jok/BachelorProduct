using System.Net.WebSockets;
using System.Text.Json;
using System.Threading.Channels;
using BachelorProduct.Contracts.V1;
using BachelorProduct.Contracts.WebSockets;

namespace BachelorProduct.Api.Services;

public sealed class WebSocketWorkerClient : IWorkerClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly Uri _workerAddress;
    private readonly Channel<ClientWebSocket> _sockets;
    private readonly SemaphoreSlim _slots;

    public WebSocketWorkerClient(IConfiguration configuration)
    {
        _workerAddress = new Uri(configuration["Worker:WebSocketAddress"] ?? "ws://127.0.0.1:5006/worker-ws");
        var poolSize = configuration.GetSection("Benchmark:ClientCounts").Get<int[]>()?.DefaultIfEmpty(1).Max() ?? 1;
        poolSize = Math.Max(1, poolSize);
        _slots = new SemaphoreSlim(poolSize, poolSize);
        _sockets = Channel.CreateBounded<ClientWebSocket>(new BoundedChannelOptions(poolSize)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = false,
            SingleWriter = false
        });
    }

    public async Task<GetCarsReply> GetCarsAsync(CancellationToken cancellationToken = default)
    {
        var response = await SendAsync(new WorkerWebSocketRequest { Operation = "GetCars" }, cancellationToken);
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
        var response = await SendAsync(new WorkerWebSocketRequest { Operation = "GetUsers" }, cancellationToken);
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
        var response = await SendAsync(new WorkerWebSocketRequest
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
        var response = await SendAsync(new WorkerWebSocketRequest { Operation = "BenchmarkEcho" }, cancellationToken);
        var reply = new GetCarsReply();
        reply.Cars.AddRange(response.Cars.Select(item => new Car
        {
            Id = item.Id, Manufacturer = item.Manufacturer, Name = item.Name, Price = item.Price, Year = item.Year
        }));
        return reply;
    }

    private async Task<WorkerWebSocketResponse> SendAsync(
        WorkerWebSocketRequest request,
        CancellationToken cancellationToken)
    {
        var socket = await RentAsync(cancellationToken);
        var reusable = false;
        try
        {
        var requestBytes = JsonSerializer.SerializeToUtf8Bytes(request, JsonOptions);
        await socket.SendAsync(requestBytes, WebSocketMessageType.Text, true, cancellationToken);

        using var responseStream = new MemoryStream();
        var buffer = new byte[4096];
        WebSocketReceiveResult result;
        do
        {
            result = await socket.ReceiveAsync(buffer, cancellationToken);
            if (result.MessageType == WebSocketMessageType.Close)
            {
                throw new IOException("The WebSocket worker closed the connection without returning a response.");
            }
            if (result.MessageType != WebSocketMessageType.Text)
            {
                throw new InvalidDataException("The WebSocket worker returned a non-text response.");
            }

            responseStream.Write(buffer, 0, result.Count);
        } while (!result.EndOfMessage);

        var response = JsonSerializer.Deserialize<WorkerWebSocketResponse>(
            responseStream.ToArray(), JsonOptions)
            ?? throw new InvalidDataException("The worker returned an empty WebSocket response.");
        if (!response.Success)
        {
            throw new InvalidOperationException(response.Error ?? "The WebSocket worker request failed.");
        }

        reusable = socket.State == WebSocketState.Open;
        return response;
        }
        finally
        {
            if (reusable) await _sockets.Writer.WriteAsync(socket, CancellationToken.None);
            else socket.Dispose();
            _slots.Release();
        }
    }

    private async Task<ClientWebSocket> RentAsync(CancellationToken cancellationToken)
    {
        await _slots.WaitAsync(cancellationToken);
        if (_sockets.Reader.TryRead(out var socket)) return socket;
        try { return await ConnectAsync(cancellationToken); }
        catch { _slots.Release(); throw; }
    }

    private async Task<ClientWebSocket> ConnectAsync(CancellationToken cancellationToken)
    {
        var socket = new ClientWebSocket();
        try
        {
            await socket.ConnectAsync(_workerAddress, cancellationToken);
            return socket;
        }
        catch { socket.Dispose(); throw; }
    }
}
