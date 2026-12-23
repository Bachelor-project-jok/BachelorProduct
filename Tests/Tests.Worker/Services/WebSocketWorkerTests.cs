using BachelorProduct.Contracts.Models;
using BachelorProduct.Contracts.WebSockets;
using BachelorProduct.Worker.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;


namespace Tests.Worker.Services;


public sealed class WebSocketWorkerTests
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly Mock<IFakedllService> _fakedllService = new(MockBehavior.Strict);


    // Black-box tests
    [Fact]
    public async Task HandleAsync_WhenRequestIsNotAWebSocket_ReturnsBadRequest()
    {
        var context = new DefaultHttpContext();


        await CreateService().HandleAsync(context);


        Assert.Equal(StatusCodes.Status400BadRequest, context.Response.StatusCode);
    }


    [Fact]
    public async Task HandleAsync_WhenGetCarsRequestIsFragmented_ReturnsAllCarFields()
    {
        _fakedllService.Setup(service => service.GetAllCars()).ReturnsAsync(new CarModel[]
        {
            new() { Id = 21, Manufacturer = "Volvo", Name = "XC60", Price = 55000, Year = 2025 },
            new() { Id = 37, Manufacturer = "Audi", Name = "A4", Price = 32000, Year = 2021 }
        });


        var socket = new ScriptedSocket("""{"operation":"Get""", """Cars"}""");
        await CreateService().HandleAsync(CreateContext(socket));


        var response = ReadReply(socket);
        Assert.True(response.Success);
        Assert.Equal(
            new[] { (21, "Volvo", "XC60", 55000, 2025), (37, "Audi", "A4", 32000, 2021) },
            response.Cars.Select(car => (car.Id, car.Manufacturer, car.Name, car.Price, car.Year)));
    }


    [Fact]
    public async Task HandleAsync_WhenGetUsersIsRequested_ReturnsAllUserFields()
    {
        _fakedllService.Setup(service => service.GetAllUsers()).ReturnsAsync(new UserModel[]
        {
            new() { Id = 42, Username = "alice", Email = "alice@example.com" },
            new() { Id = 73, Username = "bob", Email = "bob@example.com" }
        });


        var socket = new ScriptedSocket("""{"operation":"GetUsers"}""");
        await CreateService().HandleAsync(CreateContext(socket));


        var response = ReadReply(socket);
        Assert.True(response.Success);
        Assert.Equal(
            new[] { (42, "alice", "alice@example.com"), (73, "bob", "bob@example.com") },
            response.Users.Select(user => (user.Id, user.Username, user.Email)));
    }


    [Theory]
    [InlineData("valid-password", true, 42, "alice@example.com", "admin")]
    [InlineData("wrong-password", false, 0, "", "")]
    public async Task HandleAsync_WhenLoginCompletes_ReturnsAuthenticationResult(
        string password, bool authenticated, int userId, string email, string role)
    {
        _fakedllService.Setup(service => service.Login("alice", password, out userId, out email, out role))
            .Returns(authenticated);


        var request = JsonSerializer.Serialize(new WorkerWebSocketRequest
        {
            Operation = "Login",
            Username = "alice",
            Password = password
        }, JsonOptions);
        var socket = new ScriptedSocket(request);
        await CreateService().HandleAsync(CreateContext(socket));


        var response = ReadReply(socket);
        Assert.True(response.Success);
        Assert.Equal(authenticated, response.Authenticated);
        Assert.Equal(userId, response.UserId);
        Assert.Equal(email, response.Email);
        Assert.Equal(role, response.Role);
    }


    [Theory]
    [InlineData("{", null)]
    [InlineData("""{"operation":"Unknown"}""", "Unknown WebSocket operation 'Unknown'.")]
    public async Task HandleAsync_WhenRequestIsInvalid_SendsErrorAndCloses(
        string request, string? expectedError)
    {
        var socket = new ScriptedSocket(request);
        await CreateService().HandleAsync(CreateContext(socket));


        var response = ReadReply(socket);
        Assert.False(response.Success);
        Assert.False(string.IsNullOrWhiteSpace(response.Error));
        if (expectedError is not null)
        {
            Assert.Equal(expectedError, response.Error);
        }
        Assert.Equal(WebSocketCloseStatus.InternalServerError, socket.CloseStatus);
    }


    [Fact]
    public async Task HandleAsync_WhenBenchmarkEchoIsEnabled_ReturnsBenchmarkCars()
    {
        var socket = new ScriptedSocket("""{"operation":"BenchmarkEcho"}""");
        await CreateService(benchmarkingEnabled: true).HandleAsync(CreateContext(socket));


        var response = ReadReply(socket);
        Assert.True(response.Success);
        Assert.Equal(
            new[]
            {
                (101, "Benchmark Motors", "Compact", 24500, 2025),
                (102, "Benchmark Motors", "Touring", 38750, 2026),
                (103, "Northstar", "Electric", 51200, 2025)
            },
            response.Cars.Select(car => (car.Id, car.Manufacturer, car.Name, car.Price, car.Year)));
    }


    [Fact]
    public async Task HandleAsync_WhenBenchmarkEchoIsDisabled_SendsErrorAndCloses()
    {
        var socket = new ScriptedSocket("""{"operation":"BenchmarkEcho"}""");
        await CreateService(benchmarkingEnabled: false).HandleAsync(CreateContext(socket));


        var response = ReadReply(socket);
        Assert.False(response.Success);
        Assert.Equal("Unknown WebSocket operation 'BenchmarkEcho'.", response.Error);
        Assert.Equal(WebSocketCloseStatus.InternalServerError, socket.CloseStatus);
    }


    // White-box tests
    [Fact]
    public async Task HandleAsync_WhenGetCarsIsRequested_OnlyCallsGetAllCarsOnce()
    {
        _fakedllService.Setup(service => service.GetAllCars()).ReturnsAsync(Array.Empty<CarModel>());
        var socket = new ScriptedSocket("""{"operation":"GetCars"}""");


        await CreateService().HandleAsync(CreateContext(socket));


        _fakedllService.Verify(service => service.GetAllCars(), Times.Once);
        _fakedllService.VerifyNoOtherCalls();
    }


    [Fact]
    public async Task HandleAsync_WhenGetUsersIsRequested_OnlyCallsGetAllUsersOnce()
    {
        _fakedllService.Setup(service => service.GetAllUsers()).ReturnsAsync(Array.Empty<UserModel>());
        var socket = new ScriptedSocket("""{"operation":"GetUsers"}""");


        await CreateService().HandleAsync(CreateContext(socket));


        _fakedllService.Verify(service => service.GetAllUsers(), Times.Once);
        _fakedllService.VerifyNoOtherCalls();
    }


    [Fact]
    public async Task HandleAsync_WhenLoginIsRequested_ForwardsUnchangedCredentialsOnce()
    {
        const string username = " alice ";
        const string password = " pass word ";
        var userId = 0;
        var email = string.Empty;
        var role = string.Empty;
        _fakedllService.Setup(service => service.Login(username, password, out userId, out email, out role))
            .Returns(false);
        var socket = new ScriptedSocket("""{"operation":"Login","username":" alice ","password":" pass word "}""");


        await CreateService().HandleAsync(CreateContext(socket));


        _fakedllService.Verify(service => service.Login(username, password, out userId, out email, out role), Times.Once);
        _fakedllService.VerifyNoOtherCalls();
    }


    [Theory]
    [InlineData("{")]
    [InlineData("""{"operation":"Unknown"}""")]
    public async Task HandleAsync_WhenRequestIsInvalid_DoesNotCallFakedllService(string request)
    {
        var socket = new ScriptedSocket(request);


        await CreateService().HandleAsync(CreateContext(socket));


        _fakedllService.VerifyNoOtherCalls();
    }


    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task HandleAsync_WhenBenchmarkEchoIsRequested_DoesNotCallFakedllService(bool benchmarkingEnabled)
    {
        var socket = new ScriptedSocket("""{"operation":"BenchmarkEcho"}""");


        await CreateService(benchmarkingEnabled).HandleAsync(CreateContext(socket));


        _fakedllService.VerifyNoOtherCalls();
    }


    [Fact]
    public async Task HandleAsync_WhenClientClosesBeforeSendingADispatchableMessage_DoesNotCallFakedllService()
    {
        var socket = new ScriptedSocket();


        await CreateService().HandleAsync(CreateContext(socket));


        _fakedllService.VerifyNoOtherCalls();
    }


    [Fact]
    public async Task HandleAsync_WhenRequestIsNotAWebSocket_DoesNotCallFakedllService()
    {
        await CreateService().HandleAsync(new DefaultHttpContext());


        _fakedllService.VerifyNoOtherCalls();
    }


    private WebSocketWorkerService CreateService(bool benchmarkingEnabled = false) =>
        new(_fakedllService.Object, NullLogger<WebSocketWorkerService>.Instance,
            new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Worker:BenchmarkingEnabled"] = benchmarkingEnabled.ToString()
            }).Build());


    private static DefaultHttpContext CreateContext(WebSocket socket)
    {
        var feature = new Mock<IHttpWebSocketFeature>(MockBehavior.Strict);
        feature.SetupGet(webSocket => webSocket.IsWebSocketRequest).Returns(true);
        feature.Setup(webSocket => webSocket.AcceptAsync(It.IsAny<WebSocketAcceptContext>()))
            .ReturnsAsync(socket);
        var context = new DefaultHttpContext();
        context.Features.Set(feature.Object);
        return context;
    }


    private static WorkerWebSocketResponse ReadReply(ScriptedSocket socket)
    {
        var frame = Assert.Single(socket.SentFrames);
        Assert.Equal(WebSocketMessageType.Text, frame.MessageType);
        Assert.True(frame.EndOfMessage);
        return Assert.IsType<WorkerWebSocketResponse>(
            JsonSerializer.Deserialize<WorkerWebSocketResponse>(frame.Payload, JsonOptions));
    }


    private sealed class ScriptedSocket(params string[] textFragments) : WebSocket
    {
        private int _nextFragment;
        private WebSocketCloseStatus? _closeStatus;
        private WebSocketState _state = WebSocketState.Open;


        internal List<(byte[] Payload, WebSocketMessageType MessageType, bool EndOfMessage)> SentFrames { get; } = [];
        public override WebSocketCloseStatus? CloseStatus => _closeStatus;
        public override string? CloseStatusDescription => null;
        public override string? SubProtocol => null;
        public override WebSocketState State => _state;


        public override Task<WebSocketReceiveResult> ReceiveAsync(
            ArraySegment<byte> buffer, CancellationToken cancellationToken)
        {
            if (_nextFragment == textFragments.Length)
            {
                _state = WebSocketState.CloseReceived;
                return Task.FromResult(new WebSocketReceiveResult(0, WebSocketMessageType.Close, true));
            }


            var bytes = Encoding.UTF8.GetBytes(textFragments[_nextFragment++]);
            bytes.AsSpan().CopyTo(buffer.AsSpan());
            return Task.FromResult(new WebSocketReceiveResult(
                bytes.Length, WebSocketMessageType.Text, _nextFragment == textFragments.Length));
        }


        public override Task SendAsync(ArraySegment<byte> buffer, WebSocketMessageType messageType,
            bool endOfMessage, CancellationToken cancellationToken)
        {
            SentFrames.Add((buffer.ToArray(), messageType, endOfMessage));
            return Task.CompletedTask;
        }


        public override Task CloseAsync(WebSocketCloseStatus closeStatus, string? statusDescription,
            CancellationToken cancellationToken)
        {
            _closeStatus = closeStatus;
            _state = WebSocketState.Closed;
            return Task.CompletedTask;
        }


        public override Task CloseOutputAsync(WebSocketCloseStatus closeStatus, string? statusDescription,
            CancellationToken cancellationToken) => throw new NotSupportedException();


        public override void Abort() => throw new NotSupportedException();


        public override void Dispose() => _state = WebSocketState.Closed;
    }
}
