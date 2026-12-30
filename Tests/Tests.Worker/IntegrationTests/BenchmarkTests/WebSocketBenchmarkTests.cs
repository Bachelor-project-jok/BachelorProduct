using System.Net.WebSockets;
using System.Text.Json;
using BachelorProduct.Contracts.WebSockets;
using Tests.Worker.IntegrationTests;


namespace Tests.Worker.IntegrationTests.BenchmarkTests;


[Collection(WorkerBenchmarkCollection.Name)]
public sealed class WebSocketBenchmarkTests(
    BenchmarkEchoEnabledWorkerFixture enabledWorker,
    BenchmarkDisabledWorkerFixture disabledWorker)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);


    [Fact]
    public async Task BenchmarkEcho_WhenEnabled_ReturnsBenchmarkCars()
    {
        var response = await SendAsync(
            enabledWorker.WebSocketAddress,
            new WorkerWebSocketRequest { Operation = "BenchmarkEcho" });


        Assert.True(response.Success, response.Error);
        Assert.Equal(
            new[]
            {
                (101, "Benchmark Motors", "Compact", 24500, 2025),
                (102, "Benchmark Motors", "Touring", 38750, 2026),
                (103, "Northstar", "Electric", 51200, 2025)
            },
            response.Cars.Select(car =>
                (car.Id, car.Manufacturer, car.Name, car.Price, car.Year)));
    }


    [Fact]
    public async Task BenchmarkEcho_WhenDisabled_ReturnsError()
    {
        var response = await SendAsync(
            disabledWorker.WebSocketAddress,
            new WorkerWebSocketRequest { Operation = "BenchmarkEcho" });


        Assert.False(response.Success);
        Assert.Equal("Unknown WebSocket operation 'BenchmarkEcho'.", response.Error);
    }


    private static async Task<WorkerWebSocketResponse> SendAsync(
        string address,
        WorkerWebSocketRequest request)
    {
        using var socket = new ClientWebSocket();
        await socket.ConnectAsync(new Uri(address), CancellationToken.None);


        var requestBytes = JsonSerializer.SerializeToUtf8Bytes(request, JsonOptions);
        await socket.SendAsync(
            requestBytes, WebSocketMessageType.Text, endOfMessage: true, CancellationToken.None);


        using var responseStream = new MemoryStream();
        var buffer = new byte[4096];
        ValueWebSocketReceiveResult result;
        do
        {
            result = await socket.ReceiveAsync(buffer.AsMemory(), CancellationToken.None);
            if (result.MessageType == WebSocketMessageType.Close)
            {
                throw new IOException("Worker closed the WebSocket without a response.");
            }


            responseStream.Write(buffer, 0, result.Count);
        } while (!result.EndOfMessage);


        return JsonSerializer.Deserialize<WorkerWebSocketResponse>(
                   responseStream.ToArray(), JsonOptions)
               ?? throw new InvalidDataException("Worker returned an empty WebSocket response.");
    }
}
