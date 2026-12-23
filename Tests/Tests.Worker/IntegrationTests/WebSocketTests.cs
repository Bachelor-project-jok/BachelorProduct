using System.Net.WebSockets;
using System.Text.Json;
using BachelorProduct.Contracts.WebSockets;


namespace Tests.Worker.IntegrationTests;


[Collection(WorkerIntegrationCollection.Name)]
public sealed class WebSocketTests(WorkerFixture worker)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);


    [Fact]
    public async Task GetCars_ReturnsCarsFromRunningWorker()
    {
        var response = await SendAsync(new WorkerWebSocketRequest { Operation = "GetCars" });


        Assert.True(response.Success, response.Error);
        Assert.Equal(
            new[]
            {
                (1, "Audi", "A4", 200000, 2023),
                (2, "BMW", "X5", 250000, 2020),
                (3, "Chevrolet", "Camaro", 300000, 2021)
            },
            response.Cars.Select(car =>
                (car.Id, car.Manufacturer, car.Name, car.Price, car.Year)));
    }


    [Fact]
    public async Task GetUsers_ReturnsUsersFromRunningWorker()
    {
        var response = await SendAsync(new WorkerWebSocketRequest { Operation = "GetUsers" });


        Assert.True(response.Success, response.Error);
        Assert.Equal(
            new[]
            {
                (13548472, "user1", "user1@example.com"),
                (27253840, "user2", "user2@example.com"),
                (39362830, "user3", "user3@example.com")
            },
            response.Users.Select(user =>
                (user.Id, user.Username, user.Email)));
    }


    [Theory]
    [InlineData("user1", "password1", "admin")]
    [InlineData("user2", "password2", "user")]
    [InlineData("user3", "password3", "user")]
    public async Task Login_ReturnsAuthenticated(string username, string password, string role)
    {
        var response = await SendAsync(new WorkerWebSocketRequest
        {
            Operation = "Login",
            Username = username,
            Password = password
        });


        Assert.True(response.Success, response.Error);
        Assert.True(response.Authenticated);
        Assert.Equal(username + "@example.com", response.Email);
        Assert.Equal(role, response.Role);
    }


    [Theory]
    [InlineData("wronguser", "wrongpassword")]
    [InlineData("user1", "wrongpassword")]
    public async Task LoginWrongCredentials_ReturnsEmptyRole(string username, string password)
    {
        var response = await SendAsync(new WorkerWebSocketRequest
        {
            Operation = "Login",
            Username = username,
            Password = password
        });


        Assert.True(response.Success, response.Error);
        Assert.False(response.Authenticated);
        Assert.Equal(0, response.UserId);
        Assert.Equal(string.Empty, response.Email);
        Assert.Equal(string.Empty, response.Role);
    }


    [Theory]
    [InlineData("", "password1")]
    [InlineData("user2", "")]
    [InlineData("", "")]
    public async Task LoginEmptyCredentials_ReturnsError(string username, string password)
    {
        var response = await SendAsync(new WorkerWebSocketRequest
        {
            Operation = "Login",
            Username = username,
            Password = password
        });


        Assert.False(response.Success);
        Assert.False(response.Authenticated);
        Assert.Equal(0, response.UserId);
        Assert.Equal(string.Empty, response.Email);
        Assert.Equal(string.Empty, response.Role);
        Assert.False(string.IsNullOrWhiteSpace(response.Error));
    }


    [Fact]
    public async Task WrongOperation_ReturnsError()
    {
        var response = await SendAsync(new WorkerWebSocketRequest { Operation = "WrongOperation" });


        Assert.False(response.Success);
        Assert.Equal("Unknown WebSocket operation 'WrongOperation'.", response.Error);
    }


    private async Task<WorkerWebSocketResponse> SendAsync(WorkerWebSocketRequest request)
    {
        using var socket = new ClientWebSocket();
        await socket.ConnectAsync(new Uri(worker.WebSocketAddress), CancellationToken.None);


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
