using BachelorProduct.Contracts.Models;
using BachelorProduct.Contracts.V1;
using BachelorProduct.Worker.Services;
using Grpc.Core;
using Microsoft.Extensions.Configuration;
using Moq;


namespace Tests.Worker.Services;


public sealed class GrpcWorkerServiceTests
{
    private readonly Mock<IFakedllService> _mockDllService;
    private readonly GrpcWorkerService _sut;
    private readonly ServerCallContext _context;


    public GrpcWorkerServiceTests()
    {
        _mockDllService = new Mock<IFakedllService>(MockBehavior.Strict);
        _sut = CreateService();
        _context = new Mock<ServerCallContext>().Object;
    }


    // Black-box tests
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(3)]
    public async Task GetCars_ReturnsAllCarsWithEveryFieldMapped(int count)
    {
        var expectedCars = Enumerable.Range(1, count)
            .Select(id => new CarModel
            {
                Id = id,
                Manufacturer = $"Manufacturer {id}",
                Name = $"Car {id}",
                Price = id * 1000,
                Year = 2020 + id
            })
            .ToArray();
        _mockDllService.Setup(service => service.GetAllCars()).ReturnsAsync(expectedCars);


        var reply = await _sut.GetCars(new EmptyRequest(), _context);


        Assert.Equal(expectedCars.Length, reply.Cars.Count);
        for (var index = 0; index < expectedCars.Length; index++)
        {
            Assert.Equal(expectedCars[index].Id, reply.Cars[index].Id);
            Assert.Equal(expectedCars[index].Manufacturer, reply.Cars[index].Manufacturer);
            Assert.Equal(expectedCars[index].Name, reply.Cars[index].Name);
            Assert.Equal(expectedCars[index].Price, reply.Cars[index].Price);
            Assert.Equal(expectedCars[index].Year, reply.Cars[index].Year);
        }
    }


    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(3)]
    public async Task GetUsers_ReturnsAllUsersWithEveryReplyFieldMapped(int count)
    {
        var expectedUsers = Enumerable.Range(1, count)
            .Select(id => new UserModel
            {
                Id = id,
                Username = $"user{id}",
                Email = $"user{id}@example.com"
            })
            .ToArray();
        _mockDllService.Setup(service => service.GetAllUsers()).ReturnsAsync(expectedUsers);


        var reply = await _sut.GetUsers(new EmptyRequest(), _context);


        Assert.Equal(expectedUsers.Length, reply.Users.Count);
        for (var index = 0; index < expectedUsers.Length; index++)
        {
            Assert.Equal(expectedUsers[index].Id, reply.Users[index].Id);
            Assert.Equal(expectedUsers[index].Username, reply.Users[index].Username);
            Assert.Equal(expectedUsers[index].Email, reply.Users[index].Email);
        }
    }


    [Fact]
    public async Task BenchmarkEcho_WhenEnabled_ReturnsExpectedBenchmarkCars()
    {
        var sut = CreateService(benchmarkingEnabled: true);
        var expectedCars = new[]
        {
            new CarModel { Id = 101, Manufacturer = "Benchmark Motors", Name = "Compact", Price = 24500, Year = 2025 },
            new CarModel { Id = 102, Manufacturer = "Benchmark Motors", Name = "Touring", Price = 38750, Year = 2026 },
            new CarModel { Id = 103, Manufacturer = "Northstar", Name = "Electric", Price = 51200, Year = 2025 }
        };


        var reply = await sut.BenchmarkEcho(new EmptyRequest(), _context);


        Assert.Equal(expectedCars.Length, reply.Cars.Count);
        for (var index = 0; index < expectedCars.Length; index++)
        {
            Assert.Equal(expectedCars[index].Id, reply.Cars[index].Id);
            Assert.Equal(expectedCars[index].Manufacturer, reply.Cars[index].Manufacturer);
            Assert.Equal(expectedCars[index].Name, reply.Cars[index].Name);
            Assert.Equal(expectedCars[index].Price, reply.Cars[index].Price);
            Assert.Equal(expectedCars[index].Year, reply.Cars[index].Year);
        }
    }


    [Theory]
    [InlineData(false)]
    [InlineData(null)]
    public async Task BenchmarkEcho_WhenDisabledOrSettingMissing_ReturnsUnimplemented(bool? benchmarkingEnabled)
    {
        var sut = CreateService(benchmarkingEnabled);


        var exception = await Assert.ThrowsAsync<RpcException>(
            () => sut.BenchmarkEcho(new EmptyRequest(), _context));


        Assert.Equal(StatusCode.Unimplemented, exception.StatusCode);
    }


    [Fact]
    public async Task Login_WhenRequestIsNull_ThrowsArgumentNullException()
    {
        await Assert.ThrowsAsync<ArgumentNullException>("request",
            () => _sut.Login(null!, _context));
    }


    [Theory]
    [InlineData("username", false)]
    [InlineData("password", false)]
    [InlineData("username", true)]
    [InlineData("password", true)]
    public async Task Login_WhenCredentialValidationFails_ReturnsInvalidArgument(
        string parameterName, bool argumentIsNull)
    {
        var request = new LoginRequest { Username = "alice", Password = "password" };
        ArgumentException validationException = argumentIsNull
            ? new ArgumentNullException(parameterName, "Internal validation details.")
            : new ArgumentException("Internal validation details.", parameterName);
        var userId = 0;
        var email = string.Empty;
        var role = string.Empty;
        _mockDllService.Setup(service => service.Login(
                request.Username, request.Password, out userId, out email, out role))
            .Throws(validationException);


        var exception = await Assert.ThrowsAsync<RpcException>(
            () => _sut.Login(request, _context));


        Assert.Equal(StatusCode.InvalidArgument, exception.StatusCode);
        Assert.Equal("Invalid login input.", exception.Status.Detail);
    }


    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Login_WhenFailureIsNotCredentialValidation_PropagatesException(bool missingDll)
    {
        var request = new LoginRequest { Username = "alice", Password = "password" };
        Exception dependencyException = missingDll
            ? new DllNotFoundException("fakedll.dll")
            : new ArgumentException("Unrelated failure.", "other");
        var userId = 0;
        var email = string.Empty;
        var role = string.Empty;
        _mockDllService.Setup(service => service.Login(
                request.Username, request.Password, out userId, out email, out role))
            .Throws(dependencyException);


        var exception = await Assert.ThrowsAsync(dependencyException.GetType(),
            () => _sut.Login(request, _context));


        Assert.Same(dependencyException, exception);
    }


    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Login_WhenCredentialsAreWellFormed_ReturnsAuthenticationResult(bool authenticated)
    {
        var request = new LoginRequest { Username = "alice", Password = "password" };
        var userId = authenticated ? 42 : 0;
        var email = authenticated ? "alice@example.com" : string.Empty;
        var role = authenticated ? "admin" : string.Empty;
        _mockDllService.Setup(service => service.Login(
                request.Username, request.Password, out userId, out email, out role))
            .Returns(authenticated);


        var reply = await _sut.Login(request, _context);


        Assert.Equal(authenticated, reply.Authenticated);
        Assert.Equal(userId, reply.UserId);
        Assert.Equal(email, reply.Email);
        Assert.Equal(role, reply.Role);
    }


    // White-box tests
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task GetCars_EachInvocationCallsOnlyGetAllCars(int invocationCount)
    {
        _mockDllService.Setup(service => service.GetAllCars())
            .ReturnsAsync(Array.Empty<CarModel>());


        for (var index = 0; index < invocationCount; index++)
        {
            await _sut.GetCars(new EmptyRequest(), _context);
        }


        _mockDllService.Verify(service => service.GetAllCars(), Times.Exactly(invocationCount));
        _mockDllService.VerifyNoOtherCalls();
    }


    [Fact]
    public async Task GetCars_WhenDependencyThrows_PropagatesExceptionWithoutRetrying()
    {
        var dependencyException = new InvalidOperationException("Car retrieval failed.");
        _mockDllService.Setup(service => service.GetAllCars()).ThrowsAsync(dependencyException);


        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _sut.GetCars(new EmptyRequest(), _context));


        Assert.Same(dependencyException, exception);
        _mockDllService.Verify(service => service.GetAllCars(), Times.Once);
        _mockDllService.VerifyNoOtherCalls();
    }


    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task GetUsers_EachInvocationCallsOnlyGetAllUsers(int invocationCount)
    {
        _mockDllService.Setup(service => service.GetAllUsers())
            .ReturnsAsync(Array.Empty<UserModel>());


        for (var index = 0; index < invocationCount; index++)
        {
            await _sut.GetUsers(new EmptyRequest(), _context);
        }


        _mockDllService.Verify(service => service.GetAllUsers(), Times.Exactly(invocationCount));
        _mockDllService.VerifyNoOtherCalls();
    }


    [Fact]
    public async Task GetUsers_WhenDependencyThrows_PropagatesExceptionWithoutRetrying()
    {
        var dependencyException = new InvalidOperationException("User retrieval failed.");
        _mockDllService.Setup(service => service.GetAllUsers()).ThrowsAsync(dependencyException);


        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _sut.GetUsers(new EmptyRequest(), _context));


        Assert.Same(dependencyException, exception);
        _mockDllService.Verify(service => service.GetAllUsers(), Times.Once);
        _mockDllService.VerifyNoOtherCalls();
    }


    [Fact]
    public async Task Login_WhenRequestIsNull_DoesNotCallDependency()
    {
        await Assert.ThrowsAsync<ArgumentNullException>("request",
            () => _sut.Login(null!, _context));


        _mockDllService.VerifyNoOtherCalls();
    }


    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 1)]
    [InlineData(true, 2)]
    [InlineData(false, 2)]
    public async Task Login_EachInvocationForwardsUnchangedCredentialsExactlyOnce(
        bool authenticated, int invocationCount)
    {
        var request = new LoginRequest { Username = " alice ", Password = " password " };
        var userId = authenticated ? 42 : 0;
        var email = authenticated ? "alice@example.com" : string.Empty;
        var role = authenticated ? "admin" : string.Empty;
        _mockDllService.Setup(service => service.Login(
                request.Username, request.Password, out userId, out email, out role))
            .Returns(authenticated);


        for (var index = 0; index < invocationCount; index++)
        {
            await _sut.Login(request, _context);
        }


        _mockDllService.Verify(service => service.Login(
            request.Username, request.Password, out userId, out email, out role), Times.Exactly(invocationCount));
        _mockDllService.VerifyNoOtherCalls();
    }


    [Theory]
    [InlineData("username")]
    [InlineData("password")]
    public async Task Login_WhenCredentialValidationFails_TranslatesExceptionWithoutRetrying(
        string parameterName)
    {
        var request = new LoginRequest { Username = "alice", Password = "password" };
        var userId = 0;
        var email = string.Empty;
        var role = string.Empty;
        _mockDllService.Setup(service => service.Login(
                request.Username, request.Password, out userId, out email, out role))
            .Throws(new ArgumentException("Invalid input.", parameterName));


        var exception = await Assert.ThrowsAsync<RpcException>(
            () => _sut.Login(request, _context));


        Assert.Equal(StatusCode.InvalidArgument, exception.StatusCode);
        _mockDllService.Verify(service => service.Login(
            request.Username, request.Password, out userId, out email, out role), Times.Once);
        _mockDllService.VerifyNoOtherCalls();
    }


    [Theory]
    [InlineData(null)]
    [InlineData("other")]
    public async Task Login_WhenArgumentExceptionIsNotForCredentials_PropagatesWithoutRetrying(
        string? parameterName)
    {
        var request = new LoginRequest { Username = "alice", Password = "password" };
        var dependencyException = new ArgumentException("Unrelated failure.", parameterName);
        var userId = 0;
        var email = string.Empty;
        var role = string.Empty;
        _mockDllService.Setup(service => service.Login(
                request.Username, request.Password, out userId, out email, out role))
            .Throws(dependencyException);


        var exception = await Assert.ThrowsAsync<ArgumentException>(
            () => _sut.Login(request, _context));


        Assert.Same(dependencyException, exception);
        _mockDllService.Verify(service => service.Login(
            request.Username, request.Password, out userId, out email, out role), Times.Once);
        _mockDllService.VerifyNoOtherCalls();
    }


    [Fact]
    public async Task Login_WhenDllIsMissing_PropagatesExceptionWithoutRetrying()
    {
        var request = new LoginRequest { Username = "alice", Password = "password" };
        var dependencyException = new DllNotFoundException("fakedll.dll");
        var userId = 0;
        var email = string.Empty;
        var role = string.Empty;
        _mockDllService.Setup(service => service.Login(
                request.Username, request.Password, out userId, out email, out role))
            .Throws(dependencyException);


        var exception = await Assert.ThrowsAsync<DllNotFoundException>(
            () => _sut.Login(request, _context));


        Assert.Same(dependencyException, exception);
        _mockDllService.Verify(service => service.Login(
            request.Username, request.Password, out userId, out email, out role), Times.Once);
        _mockDllService.VerifyNoOtherCalls();
    }


    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [InlineData(null)]
    public async Task BenchmarkEcho_DoesNotCallFakedllService(bool? benchmarkingEnabled)
    {
        var sut = CreateService(benchmarkingEnabled);


        if (benchmarkingEnabled == true)
        {
            await sut.BenchmarkEcho(new EmptyRequest(), _context);
        }
        else
        {
            await Assert.ThrowsAsync<RpcException>(
                () => sut.BenchmarkEcho(new EmptyRequest(), _context));
        }


        _mockDllService.VerifyNoOtherCalls();
    }


    private GrpcWorkerService CreateService(bool? benchmarkingEnabled = null)
    {
        var settings = new Dictionary<string, string?>();
        if (benchmarkingEnabled.HasValue)
        {
            settings["Worker:BenchmarkingEnabled"] = benchmarkingEnabled.Value.ToString();
        }


        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(settings)
            .Build();
        return new GrpcWorkerService(_mockDllService.Object, configuration);
    }
}

