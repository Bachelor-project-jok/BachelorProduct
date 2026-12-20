using System.Net.WebSockets;
using System.Text.Json;
using BachelorProduct.Contracts.WebSockets;

namespace BachelorProduct.Worker.Services;

public sealed class WebSocketWorkerService(IFakedllService fakedllService, ILogger<WebSocketWorkerService> logger, IConfiguration configuration)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task HandleAsync(HttpContext context)
    {
        if (!context.WebSockets.IsWebSocketRequest)
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            return;
        }

        using var socket = await context.WebSockets.AcceptWebSocketAsync();
        try
        {
            var requestBytes = await ReceiveMessageAsync(socket, context.RequestAborted);
            var request = JsonSerializer.Deserialize<WorkerWebSocketRequest>(requestBytes, JsonOptions)
                ?? throw new InvalidDataException("The WebSocket request was empty.");
            var response = await DispatchAsync(request);
            var responseBytes = JsonSerializer.SerializeToUtf8Bytes(response, JsonOptions);
            await socket.SendAsync(responseBytes, WebSocketMessageType.Text, true, context.RequestAborted);
            await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Request completed", context.RequestAborted);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogWarning(exception, "WebSocket worker request failed");
            if (socket.State == WebSocketState.Open)
            {
                var responseBytes = JsonSerializer.SerializeToUtf8Bytes(new WorkerWebSocketResponse
                {
                    Success = false,
                    Error = exception.Message
                }, JsonOptions);
                await socket.SendAsync(responseBytes, WebSocketMessageType.Text, true, context.RequestAborted);
                await socket.CloseAsync(WebSocketCloseStatus.InternalServerError, "Request failed", context.RequestAborted);
            }
        }
    }

    private async Task<WorkerWebSocketResponse> DispatchAsync(WorkerWebSocketRequest request)
    {
        switch (request.Operation)
        {
            case "GetItems":
            {
                var items = await fakedllService.GetAllCars();
                return new WorkerWebSocketResponse
                {
                    Success = true,
                    Items = items.Select(item => new WorkerWebSocketItem
                    {
                        Id = item.Id,
                        Manufacturer = item.Manufacturer,
                        Name = item.Name,
                        Price = item.Price,
                        Year = item.Year
                    }).ToList()
                };
            }
            case "GetUsers":
            {
                var users = await fakedllService.GetAllUsers();
                return new WorkerWebSocketResponse
                {
                    Success = true,
                    Users = users.Select(user => new WorkerWebSocketUser
                    {
                        Id = user.Id,
                        Username = user.Username,
                        Email = user.Email
                    }).ToList()
                };
            }
            case "Login":
            {
                var authenticated = fakedllService.Login(
                    request.Username,
                    request.Password,
                    out var userId,
                    out var email);
                return new WorkerWebSocketResponse
                {
                    Success = true,
                    Authenticated = authenticated,
                    UserId = userId,
                    Email = email
                };
            }
            case "BenchmarkEcho" when BenchmarkEchoData.Enabled(configuration):
                return new WorkerWebSocketResponse
                {
                    Success = true,
                    Items = BenchmarkEchoData.Cars.Select(item => new WorkerWebSocketItem
                    {
                        Id = item.Id, Manufacturer = item.Manufacturer, Name = item.Name,
                        Price = item.Price, Year = item.Year
                    }).ToList()
                };
            default:
                throw new InvalidOperationException($"Unknown WebSocket operation '{request.Operation}'.");
        }
    }

    private static async Task<byte[]> ReceiveMessageAsync(WebSocket socket, CancellationToken cancellationToken)
    {
        using var stream = new MemoryStream();
        var buffer = new byte[4096];
        WebSocketReceiveResult result;
        do
        {
            result = await socket.ReceiveAsync(buffer, cancellationToken);
            if (result.MessageType == WebSocketMessageType.Close)
            {
                throw new IOException("The WebSocket client closed the connection before sending a request.");
            }
            if (result.MessageType != WebSocketMessageType.Text)
            {
                throw new InvalidDataException("The WebSocket request must be a text message.");
            }

            stream.Write(buffer, 0, result.Count);
        } while (!result.EndOfMessage);

        return stream.ToArray();
    }
}
