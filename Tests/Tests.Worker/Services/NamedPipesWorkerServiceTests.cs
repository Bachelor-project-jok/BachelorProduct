using System.IO.Pipes;
using System.Text;
using System.Text.Json;
using BachelorProduct.Contracts.Models;
using BachelorProduct.Contracts.NamedPipes;
using BachelorProduct.Worker.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;


namespace Tests.Worker.Services;


public sealed class NamedPipesWorkerServiceTests
{
    private readonly Mock<IFakedllService> _fakedllService = new(MockBehavior.Strict);


    // Black-box tests
    [Fact]
    public async Task GetCars_ReturnsAllCarFields()
    {
        _fakedllService.Setup(service => service.GetAllCars()).ReturnsAsync(new CarModel[]
        {
            new() { Id = 21, Manufacturer = "Volvo", Name = "XC60", Price = 55000, Year = 2025 },
            new() { Id = 37, Manufacturer = "Audi", Name = "A4", Price = 32000, Year = 2021 }
        });
        await using var pipe = new NamedPipeTestHarness(_fakedllService.Object);
        await pipe.StartAsync();


        var response = await pipe.SendAsync("""{"operation":"GetCars"}""");


        Assert.True(response.Success);
        Assert.Equal(
            new[] { (21, "Volvo", "XC60", 55000, 2025), (37, "Audi", "A4", 32000, 2021) },
            response.Cars.Select(car => (car.Id, car.Manufacturer, car.Name, car.Price, car.Year)));
    }


    [Fact]
    public async Task GetUsers_ReturnsAllUserFields()
    {
        _fakedllService.Setup(service => service.GetAllUsers()).ReturnsAsync(new UserModel[]
        {
            new() { Id = 42, Username = "alice", Email = "alice@example.com" },
            new() { Id = 73, Username = "bob", Email = "bob@example.com" }
        });
        await using var pipe = new NamedPipeTestHarness(_fakedllService.Object);
        await pipe.StartAsync();


        var response = await pipe.SendAsync("""{"operation":"GetUsers"}""");


        Assert.True(response.Success);
        Assert.Equal(
            new[] { (42, "alice", "alice@example.com"), (73, "bob", "bob@example.com") },
            response.Users.Select(user => (user.Id, user.Username, user.Email)));
    }


    [Theory]
    [InlineData(true, 42, "alice@example.com", "admin")]
    [InlineData(false, 0, "", "")]
    public async Task Login_WhenOperationCompletes_ReturnsAuthenticationResult(
        bool authenticated, int userId, string email, string role)
    {
        _fakedllService.Setup(service => service.Login("alice", "password", out userId, out email, out role))
            .Returns(authenticated);
        await using var pipe = new NamedPipeTestHarness(_fakedllService.Object);
        await pipe.StartAsync();


        var response = await pipe.SendAsync("""{"operation":"Login","username":"alice","password":"password"}""");


        Assert.True(response.Success);
        Assert.Equal(authenticated, response.Authenticated);
        Assert.Equal(userId, response.UserId);
        Assert.Equal(email, response.Email);
        Assert.Equal(role, response.Role);
    }


    [Fact]
    public async Task MalformedRequest_ReturnsAnErrorAndNextConnectionStillWorks()
    {
        _fakedllService.Setup(service => service.GetAllCars()).ReturnsAsync(Array.Empty<CarModel>());
        await using var pipe = new NamedPipeTestHarness(_fakedllService.Object);
        await pipe.StartAsync();


        var failure = await pipe.SendAsync("{");
        var nextResponse = await pipe.SendAsync("""{"operation":"GetCars"}""");


        Assert.False(failure.Success);
        Assert.False(string.IsNullOrWhiteSpace(failure.Error));
        Assert.True(nextResponse.Success);
        Assert.Empty(nextResponse.Cars);
    }


    [Fact]
    public async Task BenchmarkEcho_WhenEnabled_ReturnsBenchmarkCars()
    {
        await using var pipe = new NamedPipeTestHarness(_fakedllService.Object, benchmarkingEnabled: true);
        await pipe.StartAsync();


        var response = await pipe.SendAsync("""{"operation":"BenchmarkEcho"}""");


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


    [Theory]
    [InlineData("Unknown")]
    [InlineData("BenchmarkEcho")]
    public async Task UnavailableOperation_ReturnsAnError(string operation)
    {
        await using var pipe = new NamedPipeTestHarness(_fakedllService.Object);
        await pipe.StartAsync();


        var response = await pipe.SendAsync($$"""{"operation":"{{operation}}"}""");


        Assert.False(response.Success);
        Assert.Equal($"Unknown named-pipe operation '{operation}'.", response.Error);
    }


    // White-box tests
    [Fact]
    public async Task GetCars_OnlyCallsGetAllCarsOnce()
    {
        _fakedllService.Setup(service => service.GetAllCars()).ReturnsAsync(Array.Empty<CarModel>());
        await using var pipe = new NamedPipeTestHarness(_fakedllService.Object);
        await pipe.StartAsync();


        await pipe.SendAsync("""{"operation":"GetCars"}""");


        _fakedllService.Verify(service => service.GetAllCars(), Times.Once);
        _fakedllService.VerifyNoOtherCalls();
    }


    [Fact]
    public async Task GetUsers_OnlyCallsGetAllUsersOnce()
    {
        _fakedllService.Setup(service => service.GetAllUsers()).ReturnsAsync(Array.Empty<UserModel>());
        await using var pipe = new NamedPipeTestHarness(_fakedllService.Object);
        await pipe.StartAsync();


        await pipe.SendAsync("""{"operation":"GetUsers"}""");


        _fakedllService.Verify(service => service.GetAllUsers(), Times.Once);
        _fakedllService.VerifyNoOtherCalls();
    }


    [Fact]
    public async Task Login_ForwardsUnchangedCredentialsOnce()
    {
        const string username = " alice ";
        const string password = " pass word ";
        var userId = 0;
        var email = string.Empty;
        var role = string.Empty;
        _fakedllService.Setup(service => service.Login(username, password, out userId, out email, out role))
            .Returns(false);
        await using var pipe = new NamedPipeTestHarness(_fakedllService.Object);
        await pipe.StartAsync();


        await pipe.SendAsync("""{"operation":"Login","username":" alice ","password":" pass word "}""");


        _fakedllService.Verify(service => service.Login(username, password, out userId, out email, out role), Times.Once);
        _fakedllService.VerifyNoOtherCalls();
    }


    [Theory]
    [InlineData("{")]
    [InlineData("""{"operation":"Unknown"}""")]
    public async Task InvalidRequest_DoesNotCallFakedllService(string request)
    {
        await using var pipe = new NamedPipeTestHarness(_fakedllService.Object);
        await pipe.StartAsync();


        await pipe.SendAsync(request);


        _fakedllService.VerifyNoOtherCalls();
    }


    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task BenchmarkEcho_DoesNotCallFakedllService(bool benchmarkingEnabled)
    {
        await using var pipe = new NamedPipeTestHarness(_fakedllService.Object, benchmarkingEnabled);
        await pipe.StartAsync();


        await pipe.SendAsync("""{"operation":"BenchmarkEcho"}""");


        _fakedllService.VerifyNoOtherCalls();
    }


    private sealed class NamedPipeTestHarness : IAsyncDisposable
    {
        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
        private readonly string _pipeName = $"worker-test-{Guid.NewGuid():N}";
        private readonly NamedPipeWorkerService _worker;


        internal NamedPipeTestHarness(IFakedllService fakedllService, bool benchmarkingEnabled = false)
        {
            var configuration = new ConfigurationBuilder().AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["Worker:NamedPipeName"] = _pipeName,
                    ["Worker:BenchmarkingEnabled"] = benchmarkingEnabled.ToString()
                }).Build();
            _worker = new NamedPipeWorkerService(
                fakedllService, NullLogger<NamedPipeWorkerService>.Instance, configuration);
        }


        internal Task StartAsync() => _worker.StartAsync(CancellationToken.None).WaitAsync(Timeout);


        internal async Task<WorkerPipeResponse> SendAsync(string json)
        {
            using var timeout = new CancellationTokenSource(Timeout);
            using var client = new NamedPipeClientStream(".", _pipeName, PipeDirection.InOut, PipeOptions.Asynchronous);
            await client.ConnectAsync(timeout.Token);
            await client.WriteAsync(Encoding.UTF8.GetBytes(json + "\n"), timeout.Token);


            using var reader = new StreamReader(client, Encoding.UTF8);
            var response = await reader.ReadLineAsync(timeout.Token);
            Assert.NotNull(response);
            return Assert.IsType<WorkerPipeResponse>(
                JsonSerializer.Deserialize<WorkerPipeResponse>(response, JsonOptions));
        }


        public async ValueTask DisposeAsync()
        {
            try
            {
                await _worker.StopAsync(CancellationToken.None).WaitAsync(Timeout);
                if (_worker.ExecuteTask is { IsFaulted: true } execution)
                {
                    await execution;
                }
            }
            finally
            {
                _worker.Dispose();
            }
        }
    }
}
