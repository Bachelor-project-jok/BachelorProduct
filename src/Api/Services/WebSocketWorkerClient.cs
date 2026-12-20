using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using BachelorProduct.Contracts.V1;
using BachelorProduct.Contracts.WebSockets;

namespace BachelorProduct.Api.Services;

public sealed class WebSocketWorkerClient(IConfiguration configuration) : IWorkerClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly Uri _workerAddress = new(
        configuration["Worker:WebSocketAddress"] ?? "ws://127.0.0.1:5006/worker-ws");

    public async Task<GetItemsReply> GetItemsAsync(CancellationToken cancellationToken = default)
    {
        var response = await SendAsync(new WorkerWebSocketRequest { Operation = "GetItems" }, cancellationToken);
        var reply = new GetItemsReply();
        reply.Cars.AddRange(response.Items.Select(item => new Car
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
            Email = response.Email
        };
    }

    public async Task<GetItemsReply> BenchmarkEchoAsync(CancellationToken cancellationToken = default)
    {
        var response = await SendAsync(new WorkerWebSocketRequest { Operation = "BenchmarkEcho" }, cancellationToken);
        var reply = new GetItemsReply();
        reply.Cars.AddRange(response.Items.Select(item => new Car
        {
            Id = item.Id, Manufacturer = item.Manufacturer, Name = item.Name, Price = item.Price, Year = item.Year
        }));
        return reply;
    }

    private async Task<WorkerWebSocketResponse> SendAsync(
        WorkerWebSocketRequest request,
        CancellationToken cancellationToken)
    {
        using var socket = new ClientWebSocket();
        await socket.ConnectAsync(_workerAddress, cancellationToken);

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

        return response;
    }
}
